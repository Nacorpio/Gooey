using Gooey;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that a Box, the rectangle Element, draws as one quad and presents a frame only when it changes.</summary>
public sealed class BoxTests
{
    /// <summary>A fill whose channels convert to exact 8-bit values.</summary>
    private static readonly Color _blue = new(0.2f, 0.4f, 0.8f);

    /// <summary>A second fill whose channels convert to exact 8-bit values.</summary>
    private static readonly Color _red = new(0.8f, 0.2f, 0.2f);

    /// <summary>Checks that a Box draws one quad with its bounds, fill and corner radius.</summary>
    [Test]
    public async Task A_box_draws_one_quad_with_its_bounds_fill_and_corner_radius()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));

        headless.Window.AddBox(new Rect(8f, 8f, 48f, 32f), _blue, 10f);
        headless.RenderFrames();

        Quad[] expected = [new Quad(new Rect(8f, 8f, 48f, 32f), _blue, 10f)];
        await Assert.That(gpu.LastFrame.Quads.Span.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Checks that Boxes draw back to front in the order they were added.</summary>
    [Test]
    public async Task Boxes_draw_in_the_order_they_were_added()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));

        headless.Window.AddBox(new Rect(0f, 0f, 10f, 10f), _blue);
        headless.Window.AddBox(new Rect(5f, 5f, 10f, 10f), _red, 2f);
        headless.RenderFrames();

        Quad[] expected = [new Quad(new Rect(0f, 0f, 10f, 10f), _blue, 0f), new Quad(new Rect(5f, 5f, 10f, 10f), _red, 2f)];
        await Assert.That(gpu.LastFrame.Quads.Span.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Checks that changing a Box's fill presents exactly one frame, which draws the new fill.</summary>
    [Test]
    public async Task Changing_the_fill_presents_one_frame_with_the_new_color()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var box = headless.Window.AddBox(new Rect(8f, 8f, 48f, 32f), _blue, 10f);
        headless.RenderFrames();

        box.Fill = _red;
        headless.RenderFrames();
        headless.RenderFrames();

        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(2);
        await Assert.That(gpu.LastFrame.Quads.Span[0].Color).IsEqualTo(_red);
    }

    /// <summary>Checks that setting a Box property to the value it has presents no frame.</summary>
    [Test]
    public async Task Setting_the_same_values_presents_no_frame()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var box = headless.Window.AddBox(new Rect(8f, 8f, 48f, 32f), _blue, 10f);
        headless.RenderFrames();

        box.Fill = _blue;
        box.Bounds = new Rect(8f, 8f, 48f, 32f);
        box.CornerRadius = 10f;
        headless.RenderFrames();

        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(1);
    }

    /// <summary>Checks that a Box reads back the values it was given and changed to.</summary>
    [Test]
    public async Task A_box_reads_back_its_values()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        var box = headless.Window.AddBox(new Rect(1f, 2f, 3f, 4f), _blue, 1f);

        box.Bounds = new Rect(5f, 6f, 7f, 8f);
        box.CornerRadius = 3f;

        await Assert.That(box.Bounds).IsEqualTo(new Rect(5f, 6f, 7f, 8f));
        await Assert.That(box.Fill).IsEqualTo(_blue);
        await Assert.That(box.CornerRadius).IsEqualTo(3f);
    }

    /// <summary>Checks that many Boxes all draw, past the store's first capacity.</summary>
    [Test]
    public async Task Many_boxes_all_draw()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));

        for (var i = 0; i < 100; i++)
            headless.Window.AddBox(new Rect(i, 0f, 1f, 1f), _blue);
        headless.RenderFrames();

        await Assert.That(gpu.LastFrame.Quads.Length).IsEqualTo(100);
        await Assert.That(gpu.LastFrame.Quads.Span[99].Bounds.X).IsEqualTo(99f);
    }

    /// <summary>Checks that a negative corner radius is refused.</summary>
    [Test]
    public async Task A_negative_corner_radius_is_refused()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));

        await Assert.That(() => headless.Window.AddBox(new Rect(0f, 0f, 1f, 1f), _blue, -1f)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Checks that changing a Box to a negative or not-a-number corner radius is refused and leaves the radius unchanged.</summary>
    [Test]
    public async Task Setting_an_invalid_corner_radius_is_refused()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        var box = headless.Window.AddBox(new Rect(0f, 0f, 1f, 1f), _blue, 2f);

        await Assert.That(() => box.CornerRadius = -1f).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => box.CornerRadius = float.NaN).Throws<ArgumentOutOfRangeException>();

        await Assert.That(box.CornerRadius).IsEqualTo(2f);
    }
}
