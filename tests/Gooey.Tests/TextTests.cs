using Gooey;
using Gooey.Diagnostics;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that a Text Element is shaped with HarfBuzz into one Glyph Run, and is reshaped only when its text or font changes.</summary>
public sealed class TextTests
{
    /// <summary>A font every supported Windows version installs.</summary>
    private static readonly Font _segoe = new("Segoe UI", 16f);

    /// <summary>A text color whose channels convert to exact 8-bit values.</summary>
    private static readonly Color _blue = new(0.2f, 0.4f, 0.8f);

    /// <summary>Checks that a Text draws one Glyph Run with its font, size and color, one glyph per letter of plain Latin text.</summary>
    [Test]
    public async Task A_text_draws_one_glyph_run_with_its_font_size_and_color()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(200, 40));

        headless.Window.AddText(new Point(10f, 8f), "Hello", _segoe, _blue);
        headless.RenderFrames();

        var frame = gpu.LastFrame;
        var run = frame.GlyphRuns.Span[0];
        await Assert.That(frame.GlyphRuns.Length).IsEqualTo(1);
        await Assert.That(run.Face.Family).IsEqualTo("Segoe UI");
        await Assert.That(run.Size).IsEqualTo(16f);
        await Assert.That(run.Color).IsEqualTo(_blue);
        await Assert.That(run.Count).IsEqualTo(5);
        await Assert.That(frame.Glyphs.Span[run.Start].Id).IsNotEqualTo((ushort)0);
    }

    /// <summary>Checks that glyphs sit on one baseline below the origin and advance from left to right, starting at the origin.</summary>
    [Test]
    public async Task Glyphs_advance_along_one_baseline_from_the_origin()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(200, 40));

        var text = headless.Window.AddText(new Point(10f, 8f), "Hello", _segoe, _blue);
        headless.RenderFrames();

        var glyphs = gpu.LastFrame.Glyphs.Span.ToArray();
        await Assert.That(glyphs[0].X).IsEqualTo(10f);
        await Assert.That(glyphs.All(glyph => glyph.Y == glyphs[0].Y)).IsTrue();
        await Assert.That(glyphs[0].Y).IsGreaterThan(8f + 8f).And.IsLessThan(8f + text.Bounds.Height);
        await Assert.That(glyphs.Zip(glyphs.Skip(1)).All(static pair => pair.Second.X > pair.First.X)).IsTrue();
        await Assert.That(text.Bounds.Width).IsGreaterThan(glyphs[^1].X - 10f);
    }

    /// <summary>Checks that glyphs keep the fractional pixel positions that shaping gives them, so the renderer can place them at subpixel offsets.</summary>
    [Test]
    public async Task Glyph_positions_keep_fractions_of_a_pixel()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(200, 40));

        headless.Window.AddText(new Point(10.25f, 8f), "Hello", _segoe, _blue);
        headless.RenderFrames();

        var glyphs = gpu.LastFrame.Glyphs.Span.ToArray();
        await Assert.That(glyphs[0].X).IsEqualTo(10.25f);
        await Assert.That(glyphs.Any(static glyph => glyph.X != MathF.Round(glyph.X))).IsTrue();
    }

    /// <summary>Checks that text is shaped with HarfBuzz: the <c>ffi</c> of <c>office</c> becomes one ligature glyph in Calibri.</summary>
    [Test]
    public async Task Shaping_forms_ligatures()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(200, 40));

        headless.Window.AddText(new Point(0f, 0f), "office", new Font("Calibri", 16f), _blue);
        headless.RenderFrames();

        await Assert.That(gpu.LastFrame.GlyphRuns.Span[0].Count).IsEqualTo(4);
    }

    /// <summary>Checks that the font is found through the operating system, which gives its file.</summary>
    [Test]
    public async Task The_font_is_found_through_the_operating_system()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(200, 40));

        headless.Window.AddText(new Point(0f, 0f), "Hello", _segoe, _blue);
        headless.RenderFrames();

        var face = gpu.LastFrame.GlyphRuns.Span[0].Face;
        await Assert.That(File.Exists(face.File.Path)).IsTrue();
        await Assert.That(face.UnitsPerEm).IsGreaterThan(0);
    }

    /// <summary>Checks that a font that is not installed is refused when the Text is added.</summary>
    [Test]
    public async Task A_font_that_is_not_installed_is_refused()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(200, 40));

        await Assert.That(() => headless.Window.AddText(new Point(0f, 0f), "Hello", new Font("No Such Font Gooey", 16f), _blue))
            .Throws<ArgumentException>();
    }

    /// <summary>Checks that a size that is not positive is refused.</summary>
    [Test]
    public async Task A_size_that_is_not_positive_is_refused()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(200, 40));

        await Assert.That(() => headless.Window.AddText(new Point(0f, 0f), "Hello", new Font("Segoe UI", 0f), _blue))
            .Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Checks that changing the text of one Text reshapes that Element only, and the other keeps its glyphs.</summary>
    [Test]
    public async Task Changing_the_text_reshapes_only_that_element()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(200, 60));
        var first = headless.Window.AddText(new Point(0f, 0f), "Hello", _segoe, _blue);
        headless.Window.AddText(new Point(0f, 30f), "world", _segoe, _blue);
        headless.RenderFrames();
        var before = gpu.LastFrame.Glyphs.Span[5..].ToArray();

        first.Content = "Goodbye";
        headless.RenderFrames();

        var records = new FrameRecord[2];
        headless.Timeline.CopyRecent(records);
        var frame = gpu.LastFrame;
        await Assert.That(records[0].ShapedTextElements).IsEqualTo(2);
        await Assert.That(records[1].ShapedTextElements).IsEqualTo(1);
        await Assert.That(frame.GlyphRuns.Span[0].Count).IsEqualTo(7);
        await Assert.That(frame.Glyphs.Span[7..].SequenceEqual(before)).IsTrue();
    }

    /// <summary>Checks that changing the color or the origin presents one frame and reshapes nothing.</summary>
    [Test]
    public async Task Changing_the_color_or_origin_reshapes_nothing()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(200, 40));
        var text = headless.Window.AddText(new Point(0f, 0f), "Hello", _segoe, _blue);
        headless.RenderFrames();

        text.Color = Color.Black;
        text.Origin = new Point(4f, 0f);
        headless.RenderFrames();

        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(2);
        await Assert.That(headless.Timeline.TryGetLatest(out var record) && record.ShapedTextElements == 0).IsTrue();
        await Assert.That(gpu.LastFrame.GlyphRuns.Span[0].Color).IsEqualTo(Color.Black);
        await Assert.That(gpu.LastFrame.Glyphs.Span[0].X).IsEqualTo(4f);
    }

    /// <summary>Checks that changing the font reshapes the Text with the new font.</summary>
    [Test]
    public async Task Changing_the_font_reshapes_with_the_new_font()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(200, 40));
        var text = headless.Window.AddText(new Point(0f, 0f), "office", _segoe, _blue);
        headless.RenderFrames();

        text.Font = new Font("Calibri", 20f);
        headless.RenderFrames();

        var run = gpu.LastFrame.GlyphRuns.Span[0];
        await Assert.That(run.Face.Family).IsEqualTo("Calibri");
        await Assert.That(run.Size).IsEqualTo(20f);
        await Assert.That(run.Count).IsEqualTo(4);
    }

    /// <summary>Checks that setting the values a Text already has presents no frame.</summary>
    [Test]
    public async Task Setting_the_same_values_presents_no_frame()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(200, 40));
        var text = headless.Window.AddText(new Point(0f, 0f), "Hello", _segoe, _blue);
        headless.RenderFrames();

        text.Content = "Hello";
        text.Font = _segoe;
        text.Color = _blue;
        text.Origin = new Point(0f, 0f);
        headless.RenderFrames();

        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(1);
    }

    /// <summary>Checks that Text and Boxes draw back to front in the order they were added.</summary>
    [Test]
    public async Task Text_and_boxes_draw_in_the_order_they_were_added()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(200, 40));

        headless.Window.AddBox(new Rect(0f, 0f, 50f, 20f), _blue);
        headless.Window.AddText(new Point(0f, 0f), "Hello", _segoe, Color.Black);
        headless.Window.AddBox(new Rect(20f, 0f, 50f, 20f), Color.White);
        headless.RenderFrames();

        await Assert.That(gpu.LastFrame.Quads.Length).IsEqualTo(2);
        await Assert.That(gpu.LastFrame.GlyphRuns.Span[0].QuadIndex).IsEqualTo(1);
    }

    /// <summary>Checks that empty text draws an empty Glyph Run.</summary>
    [Test]
    public async Task Empty_text_draws_no_glyphs()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(200, 40));

        var text = headless.Window.AddText(new Point(0f, 0f), "", _segoe, _blue);
        headless.RenderFrames();

        await Assert.That(gpu.LastFrame.Glyphs.Length).IsEqualTo(0);
        await Assert.That(text.Bounds.Width).IsEqualTo(0f);
    }

    /// <summary>Checks that a Text reads back the values it was given and changed to.</summary>
    [Test]
    public async Task A_text_reads_back_its_values()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(200, 40));
        var text = headless.Window.AddText(new Point(1f, 2f), "Hello", _segoe, _blue);

        text.Content = "world";
        text.Origin = new Point(3f, 4f);

        await Assert.That(text.Content).IsEqualTo("world");
        await Assert.That(text.Origin).IsEqualTo(new Point(3f, 4f));
        await Assert.That(text.Font).IsEqualTo(_segoe);
        await Assert.That(text.Color).IsEqualTo(_blue);
    }
}
