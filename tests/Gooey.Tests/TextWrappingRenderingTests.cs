using System.Runtime.Versioning;
using Gooey;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests what WARP draws of wrapped Texts.</summary>
/// <remarks>
/// <para>
/// The tests use Segoe UI alone, as the golden image of one line does, which every supported Windows version installs.
/// The golden image holds Latin letters only, so no fallback font and no emoji font of the machine can change it. It
/// depends on the advances of Segoe UI: a version of the font with other advances could end a line at another word.
/// </para>
/// </remarks>
[SupportedOSPlatform("windows10.0.19045")]
public sealed class TextWrappingRenderingTests
{
    /// <summary>The largest difference allowed in any channel of the golden image, as for the golden image of one line.</summary>
    private const int GoldenTolerance = 8;

    /// <summary>The font of the Texts.</summary>
    private static readonly Font _font = new("Segoe UI", 14f);

    /// <summary>Checks that one paragraph, an explicit line break and a word too long to fit match their golden image at three widths.</summary>
    [Test]
    public void Wrapped_text_matches_its_golden_image_at_several_widths()
    {
        const string Content = "A Text that does not fit breaks into lines, well-known words too.\nPneumonoultramicroscopic!";
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(480, 180));
        var left = 8f;
        foreach (var width in new[] { 90f, 130f, 220f })
        {
            var column = headless.Window.AddBox(new Rect(left, 8f, width, 164f), new Color(0.93f, 0.93f, 0.93f));
            column.Layout = new StackLayout();
            column.AddText(default, Content, _font, Color.Black);
            left += width + 12f;
        }

        headless.RenderFrames();

        GoldenImage.AssertMatches(headless.Capture(), Path.Combine(AppContext.BaseDirectory, "Golden", "text-wrapped.png"), GoldenTolerance);
    }

    /// <summary>
    /// Checks that a Text that grows, shrinks and changes its width, redrawing only the lines that changed, has the same
    /// pixels after every step as one that is redrawn whole.
    /// </summary>
    [Test]
    public async Task Redrawing_only_changed_lines_gives_the_same_pixels_as_redrawing_everything()
    {
        const string Content = "The reply streams one token at a time, jfy WAgQ, and wraps as it grows.\n\nThen it goes on after a blank line with unbreakablelongwordsthatneverend and stops.";
        var size = new PixelSize(240, 300);
        using var partial = HeadlessWindow.OpenOnWarp(size);
        using var full = HeadlessWindow.OpenOnWarp(size);
        var (partialColumn, partialText) = Build(partial.Window);
        var (fullColumn, fullText) = Build(full.Window);

        var differences = new List<string>();
        for (var step = 0; step <= 48; step++)
        {
            var length = step < 40 ? Math.Min((step + 1) * 4, Content.Length) : Content.Length - ((step - 39) * 11);
            var width = step % 16 < 12 ? 150f : 97f;
            partialText.Content = fullText.Content = Content[..length];
            partialColumn.Bounds = fullColumn.Bounds = new Rect(10.5f, 6.25f, width, 288f);
            full.Window.Invalidate();
            partial.RenderFrames();
            full.RenderFrames();

            if (!partial.Capture().Pixels.SequenceEqual(full.Capture().Pixels))
                differences.Add($"step {step}");
        }

        await Assert.That(differences).IsEmpty();
    }

    /// <summary>Helper: adds a column with a Text and a Box that follows it.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The column and the Text.</returns>
    private static (Box Column, Text Text) Build(Window window)
    {
        var column = window.AddBox(new Rect(10.5f, 6.25f, 150f, 288f), new Color(0.9f, 0.95f, 1f));
        column.Layout = new StackLayout { Gap = 2f };
        var text = column.AddText(default, "", _font, Color.Black);
        column.AddBox(new Rect(0f, 0f, 0f, 3f), new Color(0.8f, 0.2f, 0.2f));

        return (column, text);
    }
}
