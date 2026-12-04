using Gooey;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests, through the recording backend, which picture each Image draws where, and what a change of it redraws.</summary>
public sealed class ImageTests
{
    /// <summary>The size of the windows of these tests.</summary>
    private static readonly PixelSize _size = new(320, 200);

    /// <summary>Checks that an Image is drawn as one quad that names its picture, its place and its corner radius, with the pixels the app gave.</summary>
    [Test]
    public async Task An_image_draws_the_apps_picture_where_it_is_placed()
    {
        var (gpu, headless) = Open();
        using var window = headless;
        var picture = new Picture(new PixelSize(2, 1), [new Rgba32(255, 0, 0, 255), new Rgba32(0, 0, 255, 255)]);

        headless.Window.AddImage(new Rect(10f, 20f, 40f, 30f), picture, cornerRadius: 4f);
        headless.RenderFrames();
        var images = gpu.LastFrame.Images.ToArray();

        await Assert.That(images.Length).IsEqualTo(1);
        await Assert.That(images[0].Picture).IsSameReferenceAs(picture);
        await Assert.That(images[0].Version).IsEqualTo(1);
        await Assert.That(images[0].Bounds).IsEqualTo(new Rect(10f, 20f, 40f, 30f));
        await Assert.That(images[0].CornerRadius).IsEqualTo(4f);
        await Assert.That(Pixels(images[0])).IsEqualTo("#FF0000FF #0000FFFF");
    }

    /// <summary>Checks that a backend receives colors multiplied by their opacity, so scaling never mixes in the color of a transparent pixel.</summary>
    [Test]
    public async Task A_backend_receives_the_pixels_with_premultiplied_alpha()
    {
        var (gpu, headless) = Open();
        using var window = headless;
        var picture = new Picture(new PixelSize(2, 1), [new Rgba32(255, 100, 0, 128), new Rgba32(255, 255, 255, 0)]);

        headless.Window.AddImage(new Rect(0f, 0f, 2f, 1f), picture);
        headless.RenderFrames();

        await Assert.That(Pixels(gpu.LastFrame.Images.Span[0])).IsEqualTo("#80320080 #00000000");
    }

    /// <summary>Checks that Images keep their place among Boxes and Texts in the order the Elements are drawn.</summary>
    [Test]
    public async Task Images_are_drawn_in_order_among_boxes_and_texts()
    {
        var (gpu, headless) = Open();
        using var window = headless;
        var picture = Solid(Color.Black);
        var font = new Font("Segoe UI", 12f);

        headless.Window.AddImage(new Rect(0f, 0f, 8f, 8f), picture);
        var box = headless.Window.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);
        box.AddImage(new Rect(1f, 0f, 8f, 8f), picture);
        var text = headless.Window.AddText(new Point(0f, 0f), "a", font, Color.Black);
        text.AddImage(new Rect(2f, 0f, 8f, 8f), picture);
        headless.Window.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);
        headless.RenderFrames();
        var places = gpu.LastFrame.Images.ToArray().Select(static image => $"{image.Bounds.X}:{image.QuadIndex}/{image.GlyphRunIndex}");

        await Assert.That(string.Join(' ', places)).IsEqualTo("0:0/0 1:1/0 2:1/1");
    }

    /// <summary>Checks that changing where an Image is damages the pixels it covered before and covers after.</summary>
    [Test]
    public async Task Moving_an_image_damages_where_it_was_and_where_it_is()
    {
        var (gpu, headless) = Open();
        using var window = headless;
        var image = headless.Window.AddImage(new Rect(10f, 10f, 20f, 20f), Solid(Color.Black));
        headless.RenderFrames();

        image.Bounds = new Rect(250f, 150f, 20f, 20f);
        headless.RenderFrames();

        await Assert.That(Damage(gpu)).IsEqualTo("9,9,22,22 249,149,22,22");
    }

    /// <summary>Checks that another picture, or another corner radius, redraws only the Image, and that a value it already has presents nothing.</summary>
    [Test]
    public async Task Changing_the_picture_or_corner_radius_redraws_only_the_image()
    {
        var (gpu, headless) = Open();
        using var window = headless;
        var first = Solid(Color.Black);
        var second = Solid(Color.White);
        var image = headless.Window.AddImage(new Rect(10f, 10f, 20f, 20f), first);
        headless.RenderFrames();

        image.Picture = second;
        headless.RenderFrames();
        var drawn = gpu.LastFrame.Images.Span[0].Picture;
        var changed = Damage(gpu);
        image.CornerRadius = 5f;
        headless.RenderFrames();
        image.Picture = second;
        image.CornerRadius = 5f;
        image.Bounds = image.Bounds;
        headless.RenderFrames();

        await Assert.That(drawn).IsSameReferenceAs(second);
        await Assert.That(image.Picture).IsSameReferenceAs(second);
        await Assert.That(changed).IsEqualTo("9,9,22,22");
        await Assert.That(gpu.Frames.Count).IsEqualTo(3);
    }

    /// <summary>Checks that removing an Image takes it out of the draw list and redraws where it was.</summary>
    [Test]
    public async Task Removing_an_image_stops_drawing_it()
    {
        var (gpu, headless) = Open();
        using var window = headless;
        var image = headless.Window.AddImage(new Rect(10f, 10f, 20f, 20f), Solid(Color.Black));
        headless.RenderFrames();

        image.Remove();
        headless.RenderFrames();

        await Assert.That(gpu.LastFrame.Images.Length).IsEqualTo(0);
        await Assert.That(Damage(gpu)).IsEqualTo("9,9,22,22");
        await Assert.That(() => image.Bounds).Throws<InvalidOperationException>();
    }

    /// <summary>Checks that replacing the pixels of a picture presents one frame that redraws every Image showing it, and no other.</summary>
    [Test]
    public async Task Replacing_pixels_redraws_every_image_of_the_picture_and_no_other()
    {
        var (gpu, headless) = Open();
        using var window = headless;
        var picture = Solid(Color.Black);
        var other = Solid(Color.Black);
        headless.Window.AddImage(new Rect(10f, 10f, 20f, 20f), picture);
        headless.Window.AddImage(new Rect(100f, 100f, 20f, 20f), other);
        headless.Window.AddImage(new Rect(250f, 150f, 20f, 20f), picture);
        headless.RenderFrames();
        var frames = gpu.Frames.Count;

        picture.SetPixels([new Rgba32(1, 2, 3, 255)]);
        headless.RenderFrames();
        headless.RenderFrames();
        var images = gpu.LastFrame.Images.ToArray();

        await Assert.That(gpu.Frames.Count).IsEqualTo(frames + 1);
        await Assert.That(picture.Version).IsEqualTo(2);
        await Assert.That(string.Join(' ', images.Select(static image => image.Version))).IsEqualTo("2 1 2");
        await Assert.That(Pixels(images[0])).IsEqualTo("#010203FF");
        await Assert.That(Pixels(images[1])).IsEqualTo("#000000FF");
        await Assert.That(Damage(gpu)).IsEqualTo("9,9,22,22 249,149,22,22");
    }

    /// <summary>Checks that an Image inside a Box is placed from the Box, and that moving the Box moves the Image and redraws both places.</summary>
    [Test]
    public async Task A_nested_image_is_placed_from_its_parent_and_follows_it()
    {
        var (gpu, headless) = Open();
        using var window = headless;
        var parent = headless.Window.AddGroup();
        parent.Position = new Point(100f, 50f);
        var image = parent.AddImage(new Rect(8f, 4f, 20f, 20f), Solid(Color.Black));
        headless.RenderFrames();
        var before = gpu.LastFrame.Images.Span[0].Bounds;

        parent.Position = new Point(200f, 150f);
        headless.RenderFrames();

        await Assert.That(before).IsEqualTo(new Rect(108f, 54f, 20f, 20f));
        await Assert.That(gpu.LastFrame.Images.Span[0].Bounds).IsEqualTo(new Rect(208f, 154f, 20f, 20f));
        await Assert.That(Damage(gpu)).IsEqualTo("107,53,22,22 207,153,22,22");
        await Assert.That(image.Bounds).IsEqualTo(new Rect(8f, 4f, 20f, 20f));
        await Assert.That(image.WindowPosition).IsEqualTo(new Point(208f, 154f));
    }

    /// <summary>Checks that a recorded frame keeps the pixels it was drawn with when the picture gets new ones.</summary>
    [Test]
    public async Task A_recorded_frame_keeps_the_pixels_it_drew()
    {
        var (gpu, headless) = Open();
        using var window = headless;
        var picture = Solid(Color.Black);
        headless.Window.AddImage(new Rect(0f, 0f, 8f, 8f), picture);
        headless.RenderFrames();
        var first = gpu.LastFrame;

        for (byte i = 1; i <= 5; i++)
        {
            picture.SetPixels([new Rgba32(i, i, i, 255)]);
            headless.RenderFrames();
        }

        await Assert.That(Pixels(first.Images.Span[0])).IsEqualTo("#000000FF");
        await Assert.That(Pixels(gpu.LastFrame.Images.Span[0])).IsEqualTo("#050505FF");
    }

    /// <summary>Checks that pixels replaced on another thread are presented at the next frame.</summary>
    [Test]
    public async Task Pixels_replaced_on_another_thread_are_presented()
    {
        var (gpu, headless) = Open();
        using var window = headless;
        var picture = Solid(Color.Black);
        headless.Window.AddImage(new Rect(0f, 0f, 8f, 8f), picture);
        headless.RenderFrames();

        var producer = new Thread(() => picture.SetPixels([new Rgba32(9, 9, 9, 255)]));
        producer.Start();
        producer.Join();
        headless.RenderFrames();

        await Assert.That(Pixels(gpu.LastFrame.Images.Span[0])).IsEqualTo("#090909FF");
    }

    /// <summary>Checks that a window stops watching a picture once its last Image of it is gone, and watches it again with a new one.</summary>
    [Test]
    public async Task Replacing_pixels_of_a_picture_no_image_shows_presents_nothing()
    {
        var (gpu, headless) = Open();
        using var window = headless;
        var picture = Solid(Color.Black);
        var first = headless.Window.AddImage(new Rect(0f, 0f, 8f, 8f), picture);
        var second = headless.Window.AddImage(new Rect(8f, 0f, 8f, 8f), picture);
        headless.RenderFrames();
        first.Remove();
        second.Picture = Solid(Color.White);
        headless.RenderFrames();
        var frames = gpu.Frames.Count;

        picture.SetPixels([new Rgba32(1, 1, 1, 255)]);
        headless.RenderFrames();
        var idle = gpu.Frames.Count - frames;
        second.Picture = picture;
        headless.RenderFrames();
        picture.SetPixels([new Rgba32(2, 2, 2, 255)]);
        headless.RenderFrames();

        await Assert.That(idle).IsEqualTo(0);
        await Assert.That(Pixels(gpu.LastFrame.Images.Span[0])).IsEqualTo("#020202FF");
    }

    /// <summary>Checks that a picture shared by two windows redraws both, and that closing one leaves the other working.</summary>
    [Test]
    public async Task A_picture_shared_by_two_windows_redraws_both()
    {
        var (gpu, headless) = Open();
        using var window = headless;
        var (otherGpu, other) = Open();
        var picture = Solid(Color.Black);
        headless.Window.AddImage(new Rect(0f, 0f, 8f, 8f), picture);
        other.Window.AddImage(new Rect(0f, 0f, 8f, 8f), picture);
        headless.RenderFrames();
        other.RenderFrames();

        picture.SetPixels([new Rgba32(3, 3, 3, 255)]);
        headless.RenderFrames();
        other.RenderFrames();
        var inOther = Pixels(otherGpu.LastFrame.Images.Span[0]);
        other.Dispose();
        picture.SetPixels([new Rgba32(4, 4, 4, 255)]);
        headless.RenderFrames();

        await Assert.That(inOther).IsEqualTo("#030303FF");
        await Assert.That(Pixels(gpu.LastFrame.Images.Span[0])).IsEqualTo("#040404FF");
    }

    /// <summary>Checks that a redraw caused by new pixels records which Element it concerns.</summary>
    [Test]
    public async Task Replacing_pixels_records_an_invalidation_cause_for_each_image()
    {
        var (_, headless) = Open();
        using var window = headless;
        var picture = Solid(Color.Black);
        var image = headless.Window.AddImage(new Rect(0f, 0f, 8f, 8f), picture);
        headless.RenderFrames();

        using var log = InvalidationCauseLog.Start(16);
        picture.SetPixels([new Rgba32(3, 3, 3, 255)]);
        headless.RenderFrames();
        var causes = log.ToArray().Where(cause => cause.WindowId == headless.Window.Id).ToArray();

        await Assert.That(causes.Length).IsEqualTo(1);
        await Assert.That(causes[0].Element).IsEqualTo(image.Id);
        await Assert.That(causes[0].Reason).IsEqualTo(InvalidationReason.ElementChanged);
    }

    /// <summary>Checks that a Component adds an Image through its setup, and that a Signal bound to the picture swaps it.</summary>
    [Test]
    public async Task A_component_binds_the_picture_of_its_image_to_a_signal()
    {
        var (gpu, headless) = Open();
        using var window = headless;
        var first = Solid(Color.Black);
        var second = Solid(Color.White);
        var current = new Signal<Picture>(first);

        var mounted = headless.Window.Mount(
            static (ComponentSetup setup, Signal<Picture> current) =>
            {
                var image = setup.AddImage(new Rect(0f, 0f, 8f, 8f), current.Value);
                image.BindPicture(current);

                return image;
            },
            current);
        headless.RenderFrames();
        current.Value = second;
        headless.RenderFrames();
        var bound = gpu.LastFrame.Images.Span[0].Picture;
        mounted.Remove();
        headless.RenderFrames();

        await Assert.That(bound).IsSameReferenceAs(second);
        await Assert.That(gpu.LastFrame.Images.Length).IsEqualTo(0);
    }

    /// <summary>Checks that an Image can hold children and be moved among its siblings like any Element.</summary>
    [Test]
    public async Task An_image_holds_children_and_moves_among_its_siblings()
    {
        var (gpu, headless) = Open();
        using var window = headless;
        var first = headless.Window.AddImage(new Rect(1f, 0f, 8f, 8f), Solid(Color.Black));
        first.AddImage(new Rect(4f, 0f, 8f, 8f), Solid(Color.Black));
        headless.Window.AddImage(new Rect(3f, 0f, 8f, 8f), Solid(Color.Black));

        first.MoveToEnd();
        headless.RenderFrames();
        var order = gpu.LastFrame.Images.ToArray().Select(static image => image.Bounds.X);

        await Assert.That(string.Join(' ', order)).IsEqualTo("3 1 5");
    }

    /// <summary>Checks that a picture refuses a size it cannot have and pixels that do not fill it, and that an Image needs a picture.</summary>
    [Test]
    public async Task Invalid_pictures_and_images_are_refused()
    {
        var (_, headless) = Open();
        using var window = headless;
        var picture = Solid(Color.Black);
        var image = headless.Window.AddImage(new Rect(0f, 0f, 8f, 8f), picture);

        await Assert.That(() => new Picture(new PixelSize(0, 1), [])).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => new Picture(new PixelSize(Picture.MaxDimension + 1, 1), [])).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => new Picture(new PixelSize(2, 2), new Rgba32[3])).Throws<ArgumentException>();
        await Assert.That(() => picture.SetPixels(new Rgba32[2])).Throws<ArgumentException>();
        await Assert.That(() => headless.Window.AddImage(default, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => image.Picture = null!).Throws<ArgumentNullException>();
        await Assert.That(() => headless.Window.AddImage(default, picture, -1f)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(picture.Version).IsEqualTo(1);
    }

    /// <summary>Helper: opens a headless window on a new recording backend.</summary>
    /// <returns>The backend and the window.</returns>
    private static (RecordingGpuBackend Gpu, HeadlessWindow Headless) Open()
    {
        var gpu = new RecordingGpuBackend();

        return (gpu, new HeadlessWindow(gpu, _size));
    }

    /// <summary>Helper: creates a picture of one opaque pixel.</summary>
    /// <param name="color">Black or white.</param>
    /// <returns>The picture.</returns>
    private static Picture Solid(Color color)
    {
        var value = color == Color.Black ? (byte)0 : (byte)255;

        return new Picture(new PixelSize(1, 1), [new Rgba32(value, value, value, 255)]);
    }

    /// <summary>Helper: formats the pixels of an Image quad.</summary>
    /// <param name="image">The Image quad.</param>
    /// <returns>The pixels as hexadecimal colors.</returns>
    private static string Pixels(ImageQuad image) => string.Join(' ', image.Pixels.ToArray());

    /// <summary>Helper: formats the Damage of the last frame.</summary>
    /// <param name="gpu">The backend.</param>
    /// <returns>The regions, from top to bottom.</returns>
    private static string Damage(RecordingGpuBackend gpu) => string.Join(' ', gpu.LastFrame.Damage.ToArray()
        .OrderBy(static region => region.Y)
        .ThenBy(static region => region.X)
        .Select(static region => $"{region.X},{region.Y},{region.Width},{region.Height}"));
}
