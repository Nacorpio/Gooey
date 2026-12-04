using System.Runtime.Versioning;
using System.Text;
using Gooey;
using Gooey.Diagnostics;
using Gooey.Platform.Windows;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests font fallback with the fonts of Windows: what the default chain finds, what WARP draws, and what reshaping allocates.</summary>
/// <remarks>
/// <para>
/// The tests rely on Segoe UI, Segoe UI Symbol, Microsoft YaHei and Malgun Gothic, which belong to the base
/// installation of Windows, not to its optional font features. The golden image uses Segoe UI, Microsoft YaHei and
/// Segoe UI Symbol only, and sets a chain of the last two, so no other installed font can change it.
/// </para>
/// </remarks>
[SupportedOSPlatform("windows10.0.19045")]
public sealed class FontFallbackRenderingTests
{
    /// <summary>The largest difference allowed in any channel of the golden image, as for the golden image of one font.</summary>
    private const int GoldenTolerance = 8;

    /// <summary>The font of the Texts, which has no Chinese, Japanese or Korean characters.</summary>
    private static readonly Font _font = new("Segoe UI", 16f);

    /// <summary>The chain of the golden image, which fixes the fonts it depends on.</summary>
    private static readonly FontFallbackChain _goldenChain = new(["Microsoft YaHei", "Segoe UI Symbol"]);

    /// <summary>Checks that the fonts of Windows tell which characters they have.</summary>
    [Test]
    public async Task A_windows_font_tells_which_characters_it_has()
    {
        var fonts = WindowsFontSystem.Shared;
        fonts.TryFindFace("Segoe UI", out var segoe);
        fonts.TryFindFace("Microsoft YaHei", out var yaHei);

        await Assert.That(fonts.HasGlyph(segoe!, new Rune('a'))).IsTrue();
        await Assert.That(fonts.HasGlyph(segoe!, new Rune('中'))).IsFalse();
        await Assert.That(fonts.HasGlyph(yaHei!, new Rune('中'))).IsTrue();
    }

    /// <summary>Checks that the default chain finds fonts for Chinese, Japanese, Korean, symbols and emoji, so none of them is a missing-glyph box.</summary>
    [Test]
    public async Task The_default_chain_finds_fonts_for_cjk_symbols_and_emoji()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(400, 40));

        headless.Window.AddText(new Point(0f, 0f), "Hi 中文 かな 한글 ★⌘ 😀", _font, Color.Black);
        headless.RenderFrames();

        var frame = gpu.LastFrame;
        var families = frame.GlyphRuns.Span.ToArray().Select(static run => run.Face.Family).Distinct().ToArray();
        await Assert.That(frame.Glyphs.Span.ToArray().Any(static glyph => glyph.Id == 0)).IsFalse();
        await Assert.That(families).Contains("Segoe UI").And.Contains("Segoe UI Symbol").And.Contains("Microsoft YaHei").And.Contains("Malgun Gothic");
        await Assert.That(frame.Glyphs.Span.ToArray().Select(static glyph => glyph.Y).Distinct().Count()).IsEqualTo(1);
    }

    /// <summary>Checks that a line of Latin, Chinese, Japanese and symbols matches its stored golden image.</summary>
    [Test]
    public void A_line_of_cjk_and_symbols_matches_its_golden_image()
    {
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(280, 36));
        headless.Window.FontFallback = _goldenChain;
        headless.Window.AddText(new Point(4f, 4f), "Gooey 中文漢字 かなカナ ★☂✔⌘ ok", _font, Color.Black);

        headless.RenderFrames();

        GoldenImage.AssertMatches(headless.Capture(), Path.Combine(AppContext.BaseDirectory, "Golden", "text-fallback.png"), GoldenTolerance);
    }

    /// <summary>
    /// Checks that reshaping mixed text allocates nothing on either thread once its fonts are found and its glyphs are in
    /// the atlas, including a letter with a combining mark and a character no font has.
    /// </summary>
    [Test]
    public async Task Reshaping_mixed_text_allocates_nothing_once_the_fonts_are_found()
    {
        string[] lines = ["Gooey 中文 ★ á  한 ok", "ok 한  á ★ 中文 Gooey"];
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(280, 36));
        var text = headless.Window.AddText(new Point(4f, 4f), lines[0], _font, Color.Black);
        headless.RenderFrames();
        for (var i = 1; i <= 8; i++)
        {
            text.Content = lines[i % 2];
            headless.RenderFrames();
        }

        for (var i = 9; i <= 20; i++)
        {
            text.Content = lines[i % 2];
            headless.RenderFrames();
        }

        var records = new FrameRecord[32];
        var count = headless.Timeline.CopyRecent(records);
        var measured = records.AsSpan(count - 12, 12).ToArray();
        await Assert.That(measured.All(static frame => frame.ShapedTextElements == 1)).IsTrue();
        await Assert.That(measured.Sum(static frame => frame.UiAllocatedBytes)).IsEqualTo(0);
        await Assert.That(measured.Sum(static frame => frame.RenderAllocatedBytes)).IsEqualTo(0);
        await Assert.That(HasInk(headless.Capture())).IsTrue();
        await Assert.That(text.Bounds.Width).IsGreaterThan(100f);
        await Assert.That(CountFonts()).IsGreaterThanOrEqualTo(4);
    }

    /// <summary>Helper: counts the fonts the default chain draws the first mixed line of the allocation test with.</summary>
    /// <returns>The number of distinct font families.</returns>
    private static int CountFonts()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(240, 36));
        headless.Window.AddText(new Point(4f, 4f), "Gooey 中文 ★ á  한 ok", _font, Color.Black);
        headless.RenderFrames();

        return gpu.LastFrame.GlyphRuns.Span.ToArray().Select(static run => run.Face.Family).Distinct().Count();
    }

    /// <summary>Helper: gets whether an image of black text on white has any solid ink.</summary>
    /// <param name="image">The image.</param>
    /// <returns><see langword="true"/> when a pixel is nearly black.</returns>
    private static bool HasInk(FrameImage image)
    {
        for (var y = 0; y < image.Size.Height; y++)
        {
            for (var x = 0; x < image.Size.Width; x++)
            {
                if (image.GetPixel(x, y).R < 32)
                    return true;
            }
        }

        return false;
    }
}
