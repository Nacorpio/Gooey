using System.Runtime.Versioning;
using Gooey;
using Gooey.Diagnostics;
using Gooey.Platform.Windows;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests color emoji with Segoe UI Emoji, the emoji font of Windows: which glyphs shaping gives and what WARP draws.</summary>
/// <remarks>
/// <para>
/// These tests compare pixels with each other and with colors the emoji of every version of Segoe UI Emoji have, never
/// with stored artwork, so they hold on any Windows that has Segoe UI and Segoe UI Emoji.
/// </para>
/// </remarks>
[SupportedOSPlatform("windows10.0.19045")]
public sealed class ColorEmojiRenderingTests
{
    /// <summary>The font of most Texts.</summary>
    private static readonly Font _font = new("Segoe UI", 32f);

    /// <summary>A red that no gray or emoji yellow matches.</summary>
    private static readonly Color _red = new(1f, 0f, 0f);

    /// <summary>Checks that the font system tells the emoji font from fonts that draw in one color.</summary>
    [Test]
    public async Task The_emoji_font_of_windows_is_a_color_font()
    {
        var fonts = WindowsFontSystem.Shared;

        fonts.TryFindFace("Segoe UI Emoji", out var emoji);
        fonts.TryFindFace("Segoe UI", out var segoe);
        fonts.TryFindFace("Segoe UI Symbol", out var symbol);

        await Assert.That(emoji!.HasColorGlyphs).IsTrue();
        await Assert.That(segoe!.HasColorGlyphs).IsFalse();
        await Assert.That(symbol!.HasColorGlyphs).IsFalse();
    }

    /// <summary>Checks that an emoji in black text is drawn in the colors of the emoji font.</summary>
    [Test]
    public async Task An_emoji_is_drawn_in_color()
    {
        var image = Render("😀", _font, Color.Black);

        await Assert.That(Count(image, IsYellow)).IsGreaterThan(200);
    }

    /// <summary>Checks that the Text color does not tint an emoji: the pixels are the same in black and in red.</summary>
    [Test]
    public async Task The_text_color_does_not_tint_an_emoji()
    {
        var black = Render("😀🚀❤️", _font, Color.Black);
        var red = Render("😀🚀❤️", _font, _red);

        await Assert.That(red.Pixels.SequenceEqual(black.Pixels)).IsTrue();
    }

    /// <summary>Checks that the opacity of the Text color fades an emoji, as it fades the letters beside it.</summary>
    [Test]
    public async Task The_opacity_of_the_text_color_fades_an_emoji()
    {
        var invisible = Render("😀", _font, Color.Black with { A = 0f });
        var half = Render("😀", _font, Color.Black with { A = 0.5f });

        await Assert.That(Count(invisible, static pixel => pixel != new Rgba32(255, 255, 255, 255))).IsEqualTo(0);
        await Assert.That(Count(half, static pixel => pixel != new Rgba32(255, 255, 255, 255))).IsGreaterThan(200);
        await Assert.That(Count(half, IsYellow)).IsEqualTo(0);
    }

    /// <summary>Checks that one Glyph Run of the emoji font draws its pictures in color and its plain glyphs in the Text color.</summary>
    [Test]
    public async Task A_glyph_run_draws_color_glyphs_beside_glyphs_in_the_text_color()
    {
        var font = new Font("Segoe UI Emoji", 32f);
        var gpu = new RecordingGpuBackend();
        using var recorded = new HeadlessWindow(gpu, new PixelSize(160, 56));
        recorded.Window.AddText(new Point(4f, 4f), "H😀", font, _red);
        recorded.RenderFrames();

        var image = Render("H😀", font, _red);

        await Assert.That(gpu.LastFrame.GlyphRuns.Length).IsEqualTo(1);
        await Assert.That(Count(image, static pixel => pixel is { R: > 240, G: < 40, B: < 40 })).IsGreaterThan(20);
        await Assert.That(Count(image, IsYellow)).IsGreaterThan(200);
    }

    /// <summary>
    /// Checks that a joined family, a skin tone and a flag of a flag and a rainbow are each drawn by the emoji font as one
    /// picture, as wide as a single emoji. Segoe UI Emoji composes some of them from several glyphs placed on each other.
    /// </summary>
    /// <param name="sequence">The sequence.</param>
    [Test]
    [Arguments("👨‍👩‍👧")]
    [Arguments("👍🏽")]
    [Arguments("🏳️‍🌈")]
    public async Task An_emoji_sequence_is_drawn_as_one_picture(string sequence)
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(160, 56));
        var single = headless.Window.AddText(new Point(4f, 4f), "😀", _font, Color.Black);

        var text = headless.Window.AddText(new Point(4f, 4f), sequence, _font, Color.Black);
        headless.RenderFrames();

        var run = gpu.LastFrame.GlyphRuns.Span[^1];
        await Assert.That(run.Face.Family).IsEqualTo("Segoe UI Emoji");
        await Assert.That(text.Bounds.Width).IsLessThan(single.Bounds.Width * 1.25f);
    }

    /// <summary>Checks that every painted pixel of an emoji lies within the pixels its Glyph Run says it may paint, by which Damage is tracked.</summary>
    [Test]
    public async Task The_bounds_of_a_run_hold_every_pixel_of_its_color_glyphs()
    {
        var font = new Font("Segoe UI Emoji", 64f);
        var gpu = new RecordingGpuBackend();
        using var recorded = new HeadlessWindow(gpu, new PixelSize(160, 140));
        using var drawn = HeadlessWindow.OpenOnWarp(new PixelSize(160, 140));
        var measured = recorded.Window.AddText(new Point(40f, 20f), "", font, Color.Black);
        var painted = drawn.Window.AddText(new Point(40f, 20f), "", font, Color.Black);
        var outside = new List<string>();
        foreach (var emoji in EmojiRange())
        {
            measured.Content = emoji;
            painted.Content = emoji;
            recorded.RenderFrames();
            drawn.RenderFrames();

            var bounds = gpu.LastFrame.GlyphRuns.Span[0].Bounds;
            var image = drawn.Capture();
            for (var y = 0; y < image.Size.Height; y++)
            {
                for (var x = 0; x < image.Size.Width; x++)
                {
                    if (image.GetPixel(x, y) != new Rgba32(255, 255, 255, 255) && (x < bounds.X || x >= bounds.Right || y < bounds.Y || y >= bounds.Bottom))
                        outside.Add($"{emoji} at {x},{y} outside {bounds}");
                }
            }
        }

        await Assert.That(outside.Take(10)).IsEmpty();
    }

    /// <summary>
    /// Checks that frames with emoji allocate nothing on either thread once their fonts are found and their pictures are in
    /// the atlas: frames that redraw unchanged emoji beside a change, and frames that reshape and move lines with sequences.
    /// </summary>
    [Test]
    public async Task Frames_with_emoji_allocate_nothing_once_the_pictures_are_in_the_atlas()
    {
        string[] lines = ["ok 😀 ❤\uFE0F 👨\u200D👩\u200D👧 🇸🇪", "👍🏽 1\uFE0F\u20E3 go 🚀 ☕"];
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(320, 120));
        var box = headless.Window.AddBox(new Rect(0f, 0f, 320f, 120f), Color.White);
        headless.Window.AddText(new Point(4f, 4f), "Still 😀🚀 👨\u200D👩\u200D👧", _font, Color.Black);
        var changing = headless.Window.AddText(new Point(4f, 60f), lines[0], _font, Color.Black);
        headless.RenderFrames();
        for (var i = 1; i <= 40; i++)
            Step(i);

        for (var i = 41; i <= 56; i++)
            Step(i);

        var records = new FrameRecord[64];
        var count = headless.Timeline.CopyRecent(records);
        var measured = records.AsSpan(count - 12, 12).ToArray();
        await Assert.That(measured.Sum(static frame => frame.UiAllocatedBytes)).IsEqualTo(0);
        await Assert.That(measured.Sum(static frame => frame.RenderAllocatedBytes)).IsEqualTo(0);
        await Assert.That(measured.Count(static frame => frame.ShapedTextElements == 1)).IsEqualTo(6);
        await Assert.That(Count(headless.Capture(), IsYellow)).IsGreaterThan(200);

        // Odd frames change only the Box behind the emoji, and even frames reshape and move one line of them.
        void Step(int i)
        {
            if (i % 2 == 1)
            {
                box.Fill = i % 4 == 1 ? Color.White : new Color(0.9f, 0.9f, 0.9f);
            }
            else
            {
                changing.Content = lines[i / 2 % 2];
                changing.Origin = new Point(4f + (i % 3), 60f);
            }

            headless.RenderFrames();
        }
    }

    /// <summary>Checks that more emoji than one color page of the Glyph Atlas holds are all drawn in color.</summary>
    [Test]
    public async Task Emoji_beyond_one_color_page_are_drawn_in_color()
    {
        var font = new Font("Segoe UI Emoji", 96f);
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(1400, 1400));
        var faces = Enumerable.Range(0x1F600, 80).Concat(Enumerable.Range(0x1F910, 8)).Concat(Enumerable.Range(0x1F920, 8))
            .Select(char.ConvertFromUtf32).ToArray();
        for (var i = 0; i < faces.Length; i++)
            headless.Window.AddText(new Point(i % 10 * 140f, 20f + (i / 10 * 125f)), faces[i], font, Color.Black);

        headless.RenderFrames();

        // The last rows are drawn from a later page than the first, and a face of the first row still reads the first page.
        var image = headless.Capture();
        await Assert.That(CountIn(image, new PixelRect(0, 0, 140, 125), IsYellow)).IsGreaterThan(1000);
        for (var i = 0; i < faces.Length; i++)
            await Assert.That(CountIn(image, new PixelRect(i % 10 * 140, i / 10 * 125, 140, 125), IsColorful)).IsGreaterThan(100);
    }

    /// <summary>Helper: lists emoji of several blocks, many of which have color layers that reach past their plain outline.</summary>
    /// <returns>The emoji.</returns>
    private static IEnumerable<string> EmojiRange() =>
        Enumerable.Range(0x1F300, 0x100).Concat(Enumerable.Range(0x1F400, 0x100)).Concat(Enumerable.Range(0x1F600, 0x50)).Concat(Enumerable.Range(0x1F680, 0x40))
            .Select(char.ConvertFromUtf32)
            .Concat(["👨‍👩‍👧‍👦", "🏳️‍🌈", "1️⃣", "❤️"]);

    /// <summary>Helper: draws one Text on WARP.</summary>
    /// <param name="content">The content.</param>
    /// <param name="font">The font.</param>
    /// <param name="color">The Text color.</param>
    /// <returns>The frame.</returns>
    private static FrameImage Render(string content, Font font, Color color)
    {
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(160, 56));
        headless.Window.AddText(new Point(4f, 4f), content, font, color);
        headless.RenderFrames();

        return headless.Capture();
    }

    /// <summary>Helper: gets whether a pixel is the yellow of an emoji face.</summary>
    /// <param name="pixel">The pixel.</param>
    /// <returns><see langword="true"/> when it is yellow or orange.</returns>
    private static bool IsYellow(Rgba32 pixel) => pixel is { R: > 220, G: > 140, B: < 100 };

    /// <summary>Helper: gets whether a pixel has a hue, which black text on white never has.</summary>
    /// <param name="pixel">The pixel.</param>
    /// <returns><see langword="true"/> when its channels differ clearly.</returns>
    private static bool IsColorful(Rgba32 pixel) => Math.Max(pixel.R, Math.Max(pixel.G, pixel.B)) - Math.Min(pixel.R, Math.Min(pixel.G, pixel.B)) > 40;

    /// <summary>Helper: counts the pixels of an image that match.</summary>
    /// <param name="image">The image.</param>
    /// <param name="matches">The test of a pixel.</param>
    /// <returns>The number of pixels.</returns>
    private static int Count(FrameImage image, Func<Rgba32, bool> matches) => CountIn(image, new PixelRect(0, 0, image.Size.Width, image.Size.Height), matches);

    /// <summary>Helper: counts the pixels of a region of an image that match.</summary>
    /// <param name="image">The image.</param>
    /// <param name="region">The region, within the image.</param>
    /// <param name="matches">The test of a pixel.</param>
    /// <returns>The number of pixels.</returns>
    private static int CountIn(FrameImage image, PixelRect region, Func<Rgba32, bool> matches)
    {
        var count = 0;
        for (var y = region.Y; y < region.Bottom; y++)
        {
            for (var x = region.X; x < region.Right; x++)
            {
                if (matches(image.GetPixel(x, y)))
                    count++;
            }
        }

        return count;
    }
}
