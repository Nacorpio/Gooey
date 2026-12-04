using System.Runtime.Versioning;
using Gooey;
using Gooey.Diagnostics;
using Gooey.Platform;
using Gooey.Rendering;
using Gooey.Rendering.D3D12;
using Gooey.Testing;

/// <summary>Tests that Direct3D 12 on WARP draws Images, and uploads, shares, updates and releases their pictures.</summary>
[SupportedOSPlatform("windows10.0.19045")]
public sealed class ImageRenderingTests
{
    /// <summary>The size of most windows of these tests.</summary>
    private static readonly PixelSize _size = new(160, 120);

    /// <summary>White, as a captured pixel.</summary>
    private static readonly Rgba32 _white = new(255, 255, 255, 255);

    /// <summary>Checks that an Image at the size of its picture and on whole pixels shows exactly the pixels of the picture.</summary>
    [Test]
    public async Task At_its_natural_size_an_image_copies_the_pixels_of_its_picture()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        var size = new PixelSize(5, 3);
        var pixels = new Rgba32[15];
        for (var i = 0; i < pixels.Length; i++)
            pixels[i] = new Rgba32((byte)(i * 17), (byte)(255 - (i * 11)), (byte)(i * 7), 255);

        headless.Window.AddImage(new Rect(8f, 6f, 5f, 3f), new Picture(size, pixels));
        headless.RenderFrames();
        var image = headless.Capture();

        var differences = new List<string>();
        for (var y = 0; y < size.Height; y++)
        {
            for (var x = 0; x < size.Width; x++)
            {
                if (image.GetPixel(8 + x, 6 + y) != pixels[(y * size.Width) + x])
                    differences.Add($"{x},{y}: {image.GetPixel(8 + x, 6 + y)} instead of {pixels[(y * size.Width) + x]}");
            }
        }

        await Assert.That(differences).IsEmpty();
        await Assert.That(image.GetPixel(7, 6)).IsEqualTo(_white);
        await Assert.That(image.GetPixel(13, 8)).IsEqualTo(_white);
    }

    /// <summary>Checks that a half-transparent pixel blends with what is below in gamma sRGB, and a transparent one leaves it.</summary>
    [Test]
    public async Task Translucent_and_transparent_pixels_blend_over_what_is_below()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        var picture = new Picture(new PixelSize(2, 1), [new Rgba32(255, 0, 0, 128), new Rgba32(0, 255, 0, 0)]);

        headless.Window.AddImage(new Rect(4f, 4f, 2f, 1f), picture);
        headless.Window.AddBox(new Rect(20f, 4f, 2f, 1f), Color.Black);
        headless.Window.AddImage(new Rect(20f, 4f, 2f, 1f), picture);
        headless.RenderFrames();
        var image = headless.Capture();

        await Assert.That(image.GetPixel(4, 4)).IsEqualTo(new Rgba32(255, 127, 127, 255));
        await Assert.That(image.GetPixel(5, 4)).IsEqualTo(_white);
        await Assert.That(image.GetPixel(20, 4)).IsEqualTo(new Rgba32(128, 0, 0, 255));
        await Assert.That(image.GetPixel(21, 4)).IsEqualTo(new Rgba32(0, 0, 0, 255));
    }

    /// <summary>Checks that enlarging interpolates between pixels, without mixing in the color of a transparent one.</summary>
    [Test]
    public async Task An_enlarged_image_interpolates_without_fringes()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        var fading = new Picture(new PixelSize(2, 1), [new Rgba32(255, 0, 0, 0), _white]);
        var gradient = new Picture(new PixelSize(2, 1), [new Rgba32(0, 0, 0, 255), _white]);

        headless.Window.AddImage(new Rect(0f, 0f, 80f, 20f), fading);
        headless.Window.AddImage(new Rect(0f, 40f, 80f, 20f), gradient);
        headless.RenderFrames();
        var image = headless.Capture();

        var fringes = Enumerable.Range(0, 80).Count(x => image.GetPixel(x, 10).G < 254 || image.GetPixel(x, 10).B < 254);
        await Assert.That(fringes).IsEqualTo(0);
        await Assert.That(image.GetPixel(0, 50).R).IsEqualTo((byte)0);
        await Assert.That((int)image.GetPixel(39, 50).R).IsBetween(110, 145);
        await Assert.That((int)image.GetPixel(30, 50).R).IsBetween(50, 90);
        await Assert.That(image.GetPixel(79, 50).R).IsEqualTo((byte)255);
    }

    /// <summary>Checks that shrinking averages all the pixels each drawn pixel covers, instead of skipping some.</summary>
    [Test]
    public async Task A_shrunk_image_averages_the_pixels_it_covers()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);

        headless.Window.AddImage(new Rect(8f, 8f, 16f, 16f), Stripes(new PixelSize(64, 64), 4));
        headless.Window.AddImage(new Rect(40f, 8f, 1f, 1f), Solid(new PixelSize(7, 5), new Rgba32(200, 100, 50, 255)));
        headless.RenderFrames();
        var image = headless.Capture();

        await Assert.That((int)image.GetPixel(12, 12).R).IsBetween(61, 67);
        await Assert.That((int)image.GetPixel(19, 20).R).IsBetween(61, 67);
        await Assert.That(image.GetPixel(40, 8)).IsEqualTo(new Rgba32(200, 100, 50, 255));
    }

    /// <summary>Checks that the corner radius cuts the corners of the picture with a smooth edge.</summary>
    [Test]
    public async Task Rounded_corners_cut_the_picture()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        var blue = new Rgba32(0, 0, 255, 255);

        headless.Window.AddImage(new Rect(10f, 10f, 40f, 40f), Solid(new PixelSize(40, 40), blue), cornerRadius: 12f);
        headless.RenderFrames();
        var image = headless.Capture();

        var soft = 0;
        for (var y = 10; y < 22; y++)
        {
            for (var x = 10; x < 22; x++)
            {
                var pixel = image.GetPixel(x, y);
                if (pixel != blue && pixel != _white)
                    soft++;
            }
        }

        await Assert.That(image.GetPixel(10, 10)).IsEqualTo(_white);
        await Assert.That(image.GetPixel(49, 49)).IsEqualTo(_white);
        await Assert.That(image.GetPixel(30, 30)).IsEqualTo(blue);
        await Assert.That(image.GetPixel(30, 10)).IsEqualTo(blue);
        await Assert.That(image.GetPixel(10, 30)).IsEqualTo(blue);
        await Assert.That(soft).IsGreaterThan(4);
    }

    /// <summary>Checks that Images are drawn among Boxes and Texts in the order of their Elements.</summary>
    [Test]
    public async Task Images_are_drawn_in_order_among_boxes_and_texts_on_warp()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        var green = new Rgba32(0, 255, 0, 255);

        headless.Window.AddBox(new Rect(0f, 0f, 60f, 40f), new Color(1f, 0f, 0f));
        headless.Window.AddImage(new Rect(20f, 0f, 60f, 40f), Solid(new PixelSize(4, 4), green));
        headless.Window.AddBox(new Rect(40f, 0f, 60f, 40f), new Color(0f, 0f, 1f));
        headless.Window.AddText(new Point(0f, 60f), "████", new Font("Consolas", 24f), Color.Black);
        headless.Window.AddImage(new Rect(0f, 60f, 20f, 40f), Solid(new PixelSize(4, 4), green));
        headless.Window.AddText(new Point(40f, 60f), "████", new Font("Consolas", 24f), Color.Black);
        headless.RenderFrames();
        var image = headless.Capture();

        var covered = Enumerable.Range(60, 40).Count(y => image.GetPixel(10, y) != green);
        var written = Enumerable.Range(60, 40).Count(y => image.GetPixel(50, y).R < 16);
        await Assert.That(image.GetPixel(10, 20)).IsEqualTo(new Rgba32(255, 0, 0, 255));
        await Assert.That(image.GetPixel(30, 20)).IsEqualTo(green);
        await Assert.That(image.GetPixel(50, 20)).IsEqualTo(new Rgba32(0, 0, 255, 255));
        await Assert.That(covered).IsEqualTo(0);
        await Assert.That(written).IsGreaterThan(10);
    }

    /// <summary>Checks a scene of Images against its reference: natural, enlarged, shrunk, rounded, translucent and among other Elements.</summary>
    [Test]
    public async Task Images_match_their_golden_image()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        var window = headless.Window;
        var gradient = Gradient(new PixelSize(32, 32));
        var large = Gradient(new PixelSize(256, 256));

        window.AddBox(new Rect(0f, 56f, 160f, 64f), new Color(0.2f, 0.2f, 0.25f));
        window.AddImage(new Rect(8f, 8f, 32f, 32f), gradient);
        window.AddImage(new Rect(48f, 8f, 64f, 40f), gradient, cornerRadius: 10f);
        window.AddImage(new Rect(120f, 8f, 32f, 32f), large, cornerRadius: 16f);
        window.AddImage(new Rect(8.5f, 64.25f, 70.5f, 46.5f), large, cornerRadius: 6f);
        window.AddImage(new Rect(60f, 72f, 56f, 40f), Gradient(new PixelSize(8, 8), 140), cornerRadius: 4f);
        window.AddImage(new Rect(124f, 66f, 20.5f, 13.5f), Stripes(new PixelSize(82, 54), 3));
        window.AddText(new Point(66f, 84f), "Image", new Font("Segoe UI", 16f), Color.White);
        headless.RenderFrames();

        GoldenImage.AssertMatches(headless.Capture(), Path.Combine(AppContext.BaseDirectory, "Golden", "images.png"), tolerance: 2);
    }

    /// <summary>Checks that after every step of a series of changes, redrawing only damage gives the same pixels as redrawing everything.</summary>
    [Test]
    public async Task Image_frames_with_damage_tracking_are_pixel_identical_to_full_redraws()
    {
        using var partial = HeadlessWindow.OpenOnWarp(_size);
        using var full = HeadlessWindow.OpenOnWarp(_size);
        var partialScene = new Scene(partial.Window);
        var fullScene = new Scene(full.Window);
        partial.RenderFrames();
        full.RenderFrames();

        var differences = new List<int>();
        for (var step = 0; step < Scene.Steps; step++)
        {
            partialScene.Apply(step);
            fullScene.Apply(step);
            full.Window.Invalidate();
            partial.RenderFrames();
            full.RenderFrames();

            if (!partial.Capture().Pixels.SequenceEqual(full.Capture().Pixels))
                differences.Add(step);
        }

        await Assert.That(differences).IsEmpty();
    }

    /// <summary>Checks that a picture several Images show is uploaded by the first frame that draws it, and never again.</summary>
    [Test]
    public async Task A_picture_shared_by_several_images_is_uploaded_once()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        var picture = Solid(new PixelSize(16, 8), new Rgba32(255, 0, 0, 255));
        var first = headless.Window.AddImage(new Rect(0f, 0f, 16f, 8f), picture);
        headless.Window.AddImage(new Rect(40f, 0f, 16f, 8f), picture);
        headless.Window.AddImage(new Rect(80f, 0f, 16f, 8f), picture);

        headless.RenderFrames();
        var shown = LastPictures(headless);
        first.Bounds = new Rect(0f, 40f, 16f, 8f);
        headless.Window.AddImage(new Rect(120f, 0f, 16f, 8f), picture);
        headless.RenderFrames();
        var changed = LastPictures(headless);

        await Assert.That(shown).IsEqualTo(shown with { Uploads = 1, UploadedBytes = 16 * 8 * 4, Textures = 1, TextureBytes = 16 * 8 * 4 + 8 * 4 * 4 + 4 * 2 * 4 + 2 * 1 * 4 + 4 });
        await Assert.That(changed.Uploads).IsEqualTo(0);
        await Assert.That(changed.UploadedBytes).IsEqualTo(0);
        await Assert.That(changed.Textures).IsEqualTo(1);
        await Assert.That(headless.Capture().GetPixel(4, 44)).IsEqualTo(new Rgba32(255, 0, 0, 255));
    }

    /// <summary>Checks that the texture of a picture stays while an Image shows it, and is released when the last one is gone.</summary>
    [Test]
    public async Task The_texture_of_a_picture_is_released_with_its_last_image()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        var picture = Solid(new PixelSize(16, 16), new Rgba32(255, 0, 0, 255));
        var other = Solid(new PixelSize(8, 8), new Rgba32(0, 0, 255, 255));
        var first = headless.Window.AddImage(new Rect(0f, 0f, 16f, 16f), picture);
        var second = headless.Window.AddImage(new Rect(40f, 0f, 16f, 16f), picture);
        headless.RenderFrames();

        first.Remove();
        headless.RenderFrames();
        var one = LastPictures(headless);
        second.Picture = other;
        headless.RenderFrames();
        var swapped = LastPictures(headless);
        second.Remove();
        headless.RenderFrames();
        var none = LastPictures(headless);
        headless.Window.AddImage(new Rect(0f, 0f, 16f, 16f), picture);
        headless.RenderFrames();
        var again = LastPictures(headless);

        await Assert.That((one.Textures, one.Uploads)).IsEqualTo((1, 0));
        await Assert.That((swapped.Textures, swapped.Uploads)).IsEqualTo((1, 1));
        await Assert.That(swapped.TextureBytes).IsLessThan(one.TextureBytes);
        await Assert.That((none.Textures, none.TextureBytes)).IsEqualTo((0, 0L));
        await Assert.That((again.Textures, again.Uploads)).IsEqualTo((1, 1));
        await Assert.That(headless.Capture().GetPixel(8, 8)).IsEqualTo(new Rgba32(255, 0, 0, 255));
    }

    /// <summary>Checks that replacing the pixels of one picture uploads it alone, into the texture it has, and draws the new pixels.</summary>
    [Test]
    public async Task Replacing_pixels_uploads_that_picture_alone()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        var video = Solid(new PixelSize(16, 16), new Rgba32(255, 0, 0, 255));
        var still = Solid(new PixelSize(64, 64), new Rgba32(0, 0, 255, 255));
        headless.Window.AddImage(new Rect(0f, 0f, 16f, 16f), video);
        headless.Window.AddImage(new Rect(40f, 0f, 64f, 64f), still);
        headless.RenderFrames();
        var shown = LastPictures(headless);

        var replaced = new List<PictureStatistics>();
        var colors = new List<Rgba32>();
        for (var frame = 1; frame <= 5; frame++)
        {
            video.SetPixels(Pixels(video.Size, new Rgba32(0, (byte)(frame * 40), 0, 255)));
            headless.RenderFrames();
            replaced.Add(LastPictures(headless));
            colors.Add(headless.Capture().GetPixel(8, 8));
        }

        await Assert.That(shown.Uploads).IsEqualTo(2);
        await Assert.That(string.Join(' ', replaced.Select(static statistics => statistics.Uploads))).IsEqualTo("1 1 1 1 1");
        await Assert.That(replaced.All(static statistics => statistics.UploadedBytes == 16 * 16 * 4)).IsTrue();
        await Assert.That(replaced.All(statistics => statistics.TextureBytes == shown.TextureBytes && statistics.Textures == 2)).IsTrue();
        await Assert.That(string.Join(' ', colors.Select(static color => color.G))).IsEqualTo("40 80 120 160 200");
        await Assert.That(headless.Capture().GetPixel(72, 32)).IsEqualTo(new Rgba32(0, 0, 255, 255));
    }

    /// <summary>Checks that the smaller levels a shrunk Image reads are made again from replaced pixels, and made when an Image first shrinks.</summary>
    [Test]
    public async Task A_shrunk_image_shows_replaced_pixels()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        var picture = Solid(new PixelSize(64, 64), new Rgba32(255, 0, 0, 255));
        var image = headless.Window.AddImage(new Rect(0f, 0f, 64f, 64f), picture);
        headless.RenderFrames();

        picture.SetPixels(Pixels(picture.Size, new Rgba32(0, 255, 0, 255)));
        headless.RenderFrames();
        image.Bounds = new Rect(0f, 0f, 8f, 8f);
        headless.RenderFrames();
        var shrunk = headless.Capture().GetPixel(4, 4);
        picture.SetPixels(Pixels(picture.Size, new Rgba32(0, 0, 255, 255)));
        headless.RenderFrames();
        var replaced = headless.Capture().GetPixel(4, 4);

        await Assert.That(shrunk).IsEqualTo(new Rgba32(0, 255, 0, 255));
        await Assert.That(replaced).IsEqualTo(new Rgba32(0, 0, 255, 255));
    }

    /// <summary>Checks that hundreds of pictures each keep their own texture, as pictures come and go.</summary>
    [Test]
    public async Task Many_pictures_each_draw_their_own_pixels()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        var images = new List<(Image Image, int Cell, Rgba32 Color)>();
        for (var cell = 0; cell < 200; cell++)
            images.Add(Add(headless.Window, cell, cell));

        headless.RenderFrames();
        var wrong = new List<int>(Wrong(headless.Capture(), images));
        foreach (var (image, _, _) in images.Where(static entry => entry.Cell % 2 == 0).ToArray())
            image.Remove();
        images.RemoveAll(static entry => entry.Cell % 2 == 0);
        headless.RenderFrames();
        var halved = LastPictures(headless);
        for (var cell = 0; cell < 300; cell += 2)
            images.Add(Add(headless.Window, cell, cell + 1000));

        headless.RenderFrames();
        wrong.AddRange(Wrong(headless.Capture(), images));

        await Assert.That(wrong).IsEmpty();
        await Assert.That(halved.Textures).IsEqualTo(100);
        await Assert.That(LastPictures(headless).Textures).IsEqualTo(250);

        static (Image, int, Rgba32) Add(Window window, int cell, int seed)
        {
            var color = new Rgba32((byte)(seed % 256), (byte)(seed * 7 % 256), (byte)(seed * 13 % 256), 255);

            return (window.AddImage(new Rect(cell % 20 * 8, cell / 20 * 8, 6f, 6f), Solid(new PixelSize(6, 6), color)), cell, color);
        }

        static IEnumerable<int> Wrong(FrameImage frame, List<(Image Image, int Cell, Rgba32 Color)> images) => images
            .Where(entry => frame.GetPixel((entry.Cell % 20 * 8) + 3, (entry.Cell / 20 * 8) + 3) != entry.Color)
            .Select(static entry => entry.Cell)
            .ToArray();
    }

    /// <summary>Checks that resizing the window draws the pictures again without uploading them again.</summary>
    [Test]
    public async Task Resizing_the_window_uploads_nothing()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        headless.Window.AddImage(new Rect(0f, 0f, 16f, 16f), Solid(new PixelSize(16, 16), new Rgba32(255, 0, 0, 255)));
        headless.RenderFrames();

        headless.Window.Resize(new PixelSize(200, 150));
        headless.RenderFrames();

        await Assert.That(LastPictures(headless).Uploads).IsEqualTo(0);
        await Assert.That(headless.Capture().GetPixel(8, 8)).IsEqualTo(new Rgba32(255, 0, 0, 255));
    }

    /// <summary>Checks that the memory a large picture was uploaded through is not kept.</summary>
    [Test]
    public async Task The_staging_memory_of_a_large_picture_is_released()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        var color = new Rgba32(10, 200, 30, 255);

        headless.Window.AddImage(new Rect(0f, 0f, 64f, 64f), Solid(new PixelSize(4096, 4096), color));
        headless.RenderFrames();
        var statistics = LastPictures(headless);

        await Assert.That(statistics.UploadedBytes).IsGreaterThanOrEqualTo(4096L * 4096 * 4);
        await Assert.That(statistics.StagingBytes).IsLessThanOrEqualTo(32L * 1024 * 1024);
        await Assert.That(headless.Capture().GetPixel(32, 32)).IsEqualTo(color);
    }

    /// <summary>Checks that frames that draw unchanged Images allocate nothing on either thread.</summary>
    [Test]
    public async Task Frames_that_draw_unchanged_images_allocate_nothing()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        var picture = Gradient(new PixelSize(32, 32));
        for (var i = 0; i < 24; i++)
            headless.Window.AddImage(new Rect(i % 8 * 20, i / 8 * 20, 18f, 18f), i % 3 == 0 ? Gradient(new PixelSize(64, 64)) : picture, 4f);

        var passing = headless.Window.AddBox(new Rect(0f, 0f, 30f, 30f), new Color(0f, 0f, 0f, 0.5f));
        headless.RenderFrames();

        for (var i = 0; i < 30; i++)
        {
            passing.Bounds = new Rect(i * 4, i * 2, 30f, 30f);
            if (i % 5 == 0)
                headless.Window.Invalidate();

            headless.RenderFrames();
        }

        var frames = new FrameRecord[64];
        var count = headless.Timeline.CopyRecent(frames);
        var steady = frames.AsSpan(10, count - 10).ToArray();

        await Assert.That(count).IsEqualTo(31);
        await Assert.That(steady.Sum(static frame => frame.UiAllocatedBytes)).IsEqualTo(0);
        await Assert.That(steady.Sum(static frame => frame.RenderAllocatedBytes)).IsEqualTo(0);
        await Assert.That(steady.Sum(static frame => frame.Pictures.Uploads)).IsEqualTo(0);
    }

    /// <summary>Checks that replacing the pixels of a picture frame after frame, as a clip does, allocates nothing once under way.</summary>
    [Test]
    public async Task Frame_by_frame_replacement_allocates_nothing()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        var picture = Solid(new PixelSize(64, 64), new Rgba32(255, 0, 0, 255));
        headless.Window.AddImage(new Rect(0f, 0f, 64f, 64f), picture);
        headless.Window.AddImage(new Rect(80f, 0f, 20f, 20f), picture);
        headless.RenderFrames();
        var next = new[] { Pixels(picture.Size, new Rgba32(0, 255, 0, 255)), Pixels(picture.Size, new Rgba32(0, 0, 255, 255)) };

        var replacing = 0L;
        for (var i = 0; i < 30; i++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            picture.SetPixels(next[i % 2]);
            if (i >= 10)
                replacing += GC.GetAllocatedBytesForCurrentThread() - before;

            headless.RenderFrames();
        }

        var frames = new FrameRecord[64];
        var count = headless.Timeline.CopyRecent(frames);
        var steady = frames.AsSpan(10, count - 10).ToArray();

        await Assert.That(count).IsEqualTo(31);
        await Assert.That(replacing).IsEqualTo(0);
        await Assert.That(steady.Sum(static frame => frame.UiAllocatedBytes)).IsEqualTo(0);
        await Assert.That(steady.Sum(static frame => frame.RenderAllocatedBytes)).IsEqualTo(0);
        await Assert.That(steady.All(static frame => frame.Pictures.Uploads == 1)).IsTrue();
    }

    /// <summary>Helper: gets what the last presented frame did with pictures.</summary>
    /// <param name="headless">The window.</param>
    /// <returns>The statistics.</returns>
    private static PictureStatistics LastPictures(HeadlessWindow headless)
    {
        var frames = new FrameRecord[256];
        var count = headless.Timeline.CopyRecent(frames);

        return frames[count - 1].Pictures;
    }

    /// <summary>Helper: makes pixels of one color.</summary>
    /// <param name="size">The size.</param>
    /// <param name="color">The color.</param>
    /// <returns>The pixels.</returns>
    private static Rgba32[] Pixels(PixelSize size, Rgba32 color)
    {
        var pixels = new Rgba32[size.Width * size.Height];
        Array.Fill(pixels, color);

        return pixels;
    }

    /// <summary>Helper: makes a picture of one color.</summary>
    /// <param name="size">The size.</param>
    /// <param name="color">The color.</param>
    /// <returns>The picture.</returns>
    private static Picture Solid(PixelSize size, Rgba32 color) => new(size, Pixels(size, color));

    /// <summary>Helper: makes a picture of white columns on black, one every few pixels.</summary>
    /// <param name="size">The size.</param>
    /// <param name="period">The distance from one white column to the next.</param>
    /// <returns>The picture.</returns>
    private static Picture Stripes(PixelSize size, int period)
    {
        var pixels = new Rgba32[size.Width * size.Height];
        for (var i = 0; i < pixels.Length; i++)
            pixels[i] = i % size.Width % period == 0 ? _white : new Rgba32(0, 0, 0, 255);

        return new Picture(size, pixels);
    }

    /// <summary>Helper: makes a picture whose red grows to the right and whose green grows downwards.</summary>
    /// <param name="size">The size.</param>
    /// <param name="alpha">The opacity of every pixel.</param>
    /// <returns>The picture.</returns>
    private static Picture Gradient(PixelSize size, byte alpha = 255)
    {
        var pixels = new Rgba32[size.Width * size.Height];
        for (var y = 0; y < size.Height; y++)
        {
            for (var x = 0; x < size.Width; x++)
                pixels[(y * size.Width) + x] = new Rgba32((byte)(x * 255 / (size.Width - 1)), (byte)(y * 255 / (size.Height - 1)), 160, alpha);
        }

        return new Picture(size, pixels);
    }

    /// <summary>Overlapping Images and other Elements and a series of changes to them, built the same way in any window.</summary>
    private sealed class Scene
    {
        /// <summary>The number of steps.</summary>
        public const int Steps = 10;

        /// <summary>The window.</summary>
        private readonly Window _window;

        /// <summary>The picture whose pixels a step replaces.</summary>
        private readonly Picture _live = Gradient(new PixelSize(24, 24));

        /// <summary>A shrunk, rounded Image between pixels.</summary>
        private readonly Image _photo;

        /// <summary>A translucent Image over <see cref="_photo"/>.</summary>
        private readonly Image _glass;

        /// <summary>A Box over the Images.</summary>
        private readonly Box _box;

        /// <summary>An Image of <see cref="_live"/>.</summary>
        private readonly Image _clip;

        /// <summary>An Image added by a step and removed by a later one.</summary>
        private Image _added;

        /// <summary>Creates the scene in a window.</summary>
        /// <param name="window">The window.</param>
        public Scene(Window window)
        {
            _window = window;
            _photo = window.AddImage(new Rect(10.3f, 8.7f, 70.5f, 55.2f), Gradient(new PixelSize(200, 150)), 14f);
            _glass = window.AddImage(new Rect(50.6f, 30.1f, 60f, 50f), Gradient(new PixelSize(6, 6), 120), 9f);
            _box = window.AddBox(new Rect(70.5f, 50.5f, 40f, 30f), new Color(0f, 0.5f, 0.2f, 0.5f), 8f);
            window.AddText(new Point(20f, 40f), "Over images", new Font("Segoe UI", 18f), Color.Black);
            _clip = window.AddImage(new Rect(120.5f, 80.5f, 24f, 24f), _live);
        }

        /// <summary>Applies one step of changes.</summary>
        /// <param name="step">The step, from <c>0</c> to one less than <see cref="Steps"/>.</param>
        public void Apply(int step)
        {
            switch (step)
            {
                case 0:
                    _glass.Bounds = new Rect(58.2f, 22.9f, 60f, 50f);
                    break;
                case 1:
                    _live.SetPixels(Pixels(_live.Size, new Rgba32(220, 30, 90, 180)));
                    break;
                case 2:
                    _photo.CornerRadius = 2f;
                    break;
                case 3:
                    _glass.Picture = Stripes(new PixelSize(90, 75), 5);
                    break;
                case 4:
                    _photo.MoveToEnd();
                    break;
                case 5:
                    _added = _window.AddImage(new Rect(0.5f, 70.5f, 90f, 45f), _live, 20f);
                    break;
                case 6:
                    _box.Bounds = new Rect(100f, 70f, 40f, 30f);
                    break;
                case 7:
                    _added.Remove();
                    break;
                case 8:
                    _clip.Bounds = new Rect(150.5f, 110.5f, 24f, 24f);
                    break;
                default:
                    _glass.Remove();
                    break;
            }
        }
    }
}
