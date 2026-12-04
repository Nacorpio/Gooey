using System.Runtime.Versioning;
using Gooey;
using Gooey.Diagnostics;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that a Text renders antialiased glyphs from the Glyph Atlas through Direct3D 12 on WARP, and that its frames allocate nothing.</summary>
[SupportedOSPlatform("windows10.0.19045")]
public sealed class TextRenderingTests
{
    /// <summary>
    /// The largest difference allowed in any channel of the golden image. DirectWrite rasterizes the glyphs and may round
    /// a few edge pixels differently across Windows builds; a wrong position or weight differs by far more.
    /// </summary>
    private const int GoldenTolerance = 8;

    /// <summary>The text of the rendering tests, with round letters, stems and a descender.</summary>
    private const string Sample = "Hamburgefonstiv";

    /// <summary>The font of the rendering tests.</summary>
    private static readonly Font _font = new("Segoe UI", 16f);

    /// <summary>The default background as 8-bit pixels.</summary>
    private static readonly Rgba32 _whitePixel = new(255, 255, 255, 255);

    /// <summary>Checks that the glyphs are drawn as textured quads: solid ink in the stems, antialiased edges, and nothing outside the line.</summary>
    [Test]
    public async Task Text_draws_solid_stems_with_antialiased_edges()
    {
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(160, 32));
        headless.Window.AddText(new Point(4f, 4f), Sample, _font, Color.Black);

        headless.RenderFrames();
        var image = headless.Capture();

        var (ink, partial) = CountInk(image);
        await Assert.That(ink).IsGreaterThan(20);
        await Assert.That(partial).IsGreaterThan(20);
        await Assert.That(image.GetPixel(2, 2)).IsEqualTo(_whitePixel);
        await Assert.That(image.GetPixel(158, 30)).IsEqualTo(_whitePixel);
    }

    /// <summary>Checks that the line matches its stored golden image within <see cref="GoldenTolerance"/>.</summary>
    [Test]
    public void Text_matches_its_golden_image()
    {
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(160, 32));
        headless.Window.AddText(new Point(4f, 4f), Sample, _font, Color.Black);

        headless.RenderFrames();

        GoldenImage.AssertMatches(headless.Capture(), Path.Combine(AppContext.BaseDirectory, "Golden", "text-line.png"), GoldenTolerance);
    }

    /// <summary>
    /// Checks that partly covered pixels blend in linear light. Blending in gamma space makes black on white and white on
    /// black exact complements; in linear light both edges come out lighter, so each pair of pixels sums to more than 255.
    /// </summary>
    [Test]
    public async Task Partly_covered_pixels_blend_in_linear_light()
    {
        var darkOnLight = Render(Color.Black, Color.White, 4f);
        var lightOnDark = Render(Color.White, Color.Black, 4f);

        var pairs = 0;
        var lighter = 0;
        for (var y = 0; y < darkOnLight.Size.Height; y++)
        {
            for (var x = 0; x < darkOnLight.Size.Width; x++)
            {
                var dark = darkOnLight.GetPixel(x, y).R;
                var light = lightOnDark.GetPixel(x, y).R;
                if (dark is 0 or 255 || light is 0 or 255)
                    continue;

                pairs++;
                if (dark + light > 255 + 4)
                    lighter++;
            }
        }

        await Assert.That(pairs).IsGreaterThan(20);
        await Assert.That(lighter).IsEqualTo(pairs);
    }

    /// <summary>Checks that glyphs are placed at subpixel offsets: a quarter-pixel move changes the antialiased pixels instead of snapping to the same ones.</summary>
    [Test]
    public async Task A_quarter_pixel_move_changes_the_pixels()
    {
        var whole = Render(Color.Black, Color.White, 4f);
        var quarter = Render(Color.Black, Color.White, 4.25f);
        var next = Render(Color.Black, Color.White, 5f);

        await Assert.That(CountDifferences(whole, quarter)).IsGreaterThan(20);
        await Assert.That(CountDifferences(quarter, next)).IsGreaterThan(20);
    }

    /// <summary>Checks that text draws among Boxes in the order the Elements were added: over the Box before it, under the Box after it.</summary>
    [Test]
    public async Task Text_draws_between_the_boxes_added_before_and_after_it()
    {
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(160, 32));
        headless.Window.AddBox(new Rect(0f, 0f, 80f, 32f), new Color(0.2f, 0.4f, 0.8f));
        headless.Window.AddText(new Point(4f, 4f), Sample, _font, Color.Black);
        headless.Window.AddBox(new Rect(80f, 0f, 80f, 32f), Color.White);

        headless.RenderFrames();
        var image = headless.Capture();

        var (inkUnderBlue, _) = CountInk(image, 0, 80);
        var (inkUnderWhite, partialUnderWhite) = CountInk(image, 80, 160);
        await Assert.That(inkUnderBlue).IsGreaterThan(10);
        await Assert.That(inkUnderWhite + partialUnderWhite).IsEqualTo(0);
    }

    /// <summary>Checks that consecutive Texts with no Box between them all draw, in their own colors.</summary>
    [Test]
    public async Task Consecutive_texts_all_draw_in_their_own_colors()
    {
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(160, 64));
        headless.Window.AddText(new Point(4f, 4f), Sample, _font, Color.Black);
        headless.Window.AddText(new Point(4f, 36f), Sample, _font, new Color(1f, 0f, 0f));

        headless.RenderFrames();
        var image = headless.Capture();

        var black = 0;
        var red = 0;
        for (var y = 0; y < 64; y++)
        {
            for (var x = 0; x < 160; x++)
            {
                var pixel = image.GetPixel(x, y);
                if (y < 32 && pixel.R < 16)
                    black++;
                else if (y >= 32 && pixel.R > 240 && pixel.G < 16)
                    red++;
            }
        }

        await Assert.That(black).IsGreaterThan(20);
        await Assert.That(red).IsGreaterThan(20);
    }

    /// <summary>Checks that frames allocate nothing once the text is shaped: on the UI thread at once, on the render thread once its glyphs are in the atlas.</summary>
    [Test]
    public async Task Frames_allocate_nothing_once_the_text_is_shaped()
    {
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(160, 32));
        var text = headless.Window.AddText(new Point(4f, 4f), Sample, _font, Color.Black);
        headless.RenderFrames();

        for (var i = 0; i < 10; i++)
        {
            text.Color = new Color((i + 1) / 10f, 0f, 0f);
            text.Origin = new Point(4f + (i % 4 * 0.25f), 4f);
            headless.RenderFrames();
        }

        var frames = new FrameRecord[16];
        var count = headless.Timeline.CopyRecent(frames);
        var changes = frames.AsSpan(1, count - 1).ToArray();
        var steady = frames.AsSpan(6, count - 6).ToArray();

        await Assert.That(count).IsEqualTo(11);
        await Assert.That(changes.Sum(static frame => frame.UiAllocatedBytes)).IsEqualTo(0);
        await Assert.That(steady.Sum(static frame => frame.RenderAllocatedBytes)).IsEqualTo(0);
    }

    /// <summary>Helper: renders the sample line in one color over a background on WARP.</summary>
    /// <param name="color">The text color.</param>
    /// <param name="background">The background.</param>
    /// <param name="x">The left edge of the line, in physical pixels.</param>
    /// <returns>The rendered frame.</returns>
    private static FrameImage Render(Color color, Color background, float x)
    {
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(160, 32));
        headless.Window.Background = background;
        headless.Window.AddText(new Point(x, 4f), Sample, _font, color);

        headless.RenderFrames();

        return headless.Capture();
    }

    /// <summary>Helper: counts the fully inked pixels and the partly covered pixels of black text on white, in a range of columns.</summary>
    /// <param name="image">The image.</param>
    /// <param name="left">The first column, which is <c>0</c> unless given.</param>
    /// <param name="right">The column after the last, which is the image width unless given.</param>
    /// <returns>The number of black pixels and the number of gray pixels.</returns>
    private static (int Ink, int Partial) CountInk(FrameImage image, int left = 0, int right = int.MaxValue)
    {
        var ink = 0;
        var partial = 0;
        for (var y = 0; y < image.Size.Height; y++)
        {
            for (var x = left; x < Math.Min(right, image.Size.Width); x++)
            {
                var red = image.GetPixel(x, y).R;
                if (red < 16)
                    ink++;
                else if (red < 240)
                    partial++;
            }
        }

        return (ink, partial);
    }

    /// <summary>Helper: counts the pixels that differ between two images of the same size.</summary>
    /// <param name="first">The first image.</param>
    /// <param name="second">The second image.</param>
    /// <returns>The number of differing pixels.</returns>
    private static int CountDifferences(FrameImage first, FrameImage second)
    {
        var count = 0;
        for (var y = 0; y < first.Size.Height; y++)
        {
            for (var x = 0; x < first.Size.Width; x++)
            {
                if (first.GetPixel(x, y) != second.GetPixel(x, y))
                    count++;
            }
        }

        return count;
    }
}
