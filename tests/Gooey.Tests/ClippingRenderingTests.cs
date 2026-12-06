using System.Runtime.Versioning;
using Gooey;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that Direct3D 12 on WARP clips what the draw list says to clip, down to the rounded corners, and draws scrolled and sticky content where it is.</summary>
[SupportedOSPlatform("windows10.0.19045")]
public sealed class ClippingRenderingTests
{
    /// <summary>The largest difference of a channel that a golden image may have, which absorbs the differences of WARP versions.</summary>
    private const int GoldenTolerance = 2;

    /// <summary>The color of the window when nothing is drawn over it.</summary>
    private static readonly Rgba32 _white = new(255, 255, 255, 255);

    /// <summary>The blue of the content that overflows.</summary>
    private static readonly Color _blue = new(0.2f, 0.4f, 0.8f);

    /// <summary>Checks that content is cut at the edges of its container and at its rounded corners.</summary>
    [Test]
    public async Task A_rounded_clip_cuts_its_content_to_the_container()
    {
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(96, 64));
        var container = headless.Window.AddBox(new Rect(8f, 8f, 80f, 48f), new Color(0.9f, 0.9f, 0.9f), 16f);
        container.Overflow = Overflow.Clip;
        container.AddBox(new Rect(-20f, -20f, 200f, 36f), _blue);
        container.AddBox(new Rect(40f, 30f, 100f, 100f), new Color(0.2f, 0.7f, 0.3f));

        headless.RenderFrames();
        var image = headless.Capture();

        // The corner of the rectangle is outside the rounded corner, and the pixels past each edge are outside the container.
        await Assert.That(image.GetPixel(9, 9)).IsEqualTo(_white);
        await Assert.That(image.GetPixel(92, 20)).IsEqualTo(_white);
        await Assert.That(image.GetPixel(60, 60)).IsEqualTo(_white);
        await Assert.That(image.GetPixel(30, 14)).IsNotEqualTo(_white);
        await Assert.That(image.GetPixel(70, 50)).IsNotEqualTo(_white);
        GoldenImage.AssertMatches(image, Path.Combine(AppContext.BaseDirectory, "Golden", "rounded-clip.png"), GoldenTolerance);
    }

    /// <summary>Checks that a Text is clipped to its container, which the glyph shader does.</summary>
    [Test]
    public async Task Text_is_cut_at_the_edge_of_its_container()
    {
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(120, 40));
        var container = headless.Window.AddBox(new Rect(4f, 4f, 40f, 32f), Color.White);
        container.Overflow = Overflow.Clip;
        container.AddText(new Point(2f, 4f), "Clipping the line of text", new Font("Segoe UI", 16f), Color.Black);

        headless.RenderFrames();
        var image = headless.Capture();

        var inside = 0;
        var outside = 0;
        for (var y = 0; y < 40; y++)
        {
            for (var x = 0; x < 120; x++)
            {
                if (image.GetPixel(x, y) == _white)
                    continue;

                if (x is >= 4 and < 44 && y is >= 4 and < 36)
                    inside++;
                else
                    outside++;
            }
        }

        await Assert.That(inside).IsGreaterThan(20);
        await Assert.That(outside).IsEqualTo(0);
    }

    /// <summary>Checks that scrolled content is drawn where the offset puts it, with the sticky header of the section in view at the top.</summary>
    [Test]
    public async Task A_sticky_header_stays_at_the_top_of_a_scrolled_list()
    {
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(80, 80));
        var scroller = headless.Window.AddBox(new Rect(0f, 0f, 80f, 80f), Color.White);
        scroller.Layout = new StackLayout { Alignment = LayoutAlignment.Start };
        scroller.Overflow = Overflow.Scroll;
        var colors = new[] { new Color(0.85f, 0.9f, 1f), new Color(1f, 0.9f, 0.85f) };
        var headers = new[] { new Color(0.2f, 0.4f, 0.8f), new Color(0.8f, 0.3f, 0.2f) };
        for (var i = 0; i < 2; i++)
        {
            var section = scroller.AddBox(new Rect(0f, 0f, 80f, 100f), colors[i]);
            var header = section.AddBox(new Rect(0f, 0f, 80f, 16f), headers[i]);
            header.Positioning = Positioning.Sticky;
            header.Offsets = new PositionOffsets(Top: 0f);
        }

        scroller.ScrollOffset = new Point(0f, 130f);
        headless.RenderFrames();
        var image = headless.Capture();

        // The second header is stuck at the top, and below it the second section shows from 30 pixels in.
        await Assert.That(image.GetPixel(40, 8)).IsEqualTo(ToPixel(headers[1]));
        await Assert.That(image.GetPixel(40, 40)).IsEqualTo(ToPixel(colors[1]));
        GoldenImage.AssertMatches(image, Path.Combine(AppContext.BaseDirectory, "Golden", "sticky-header.png"), GoldenTolerance);
    }

    /// <summary>Gets the pixel a color is drawn as over white.</summary>
    /// <param name="color">An opaque color.</param>
    /// <returns>The pixel.</returns>
    private static Rgba32 ToPixel(Color color) => new((byte)MathF.Round(color.R * 255f), (byte)MathF.Round(color.G * 255f), (byte)MathF.Round(color.B * 255f), 255);
}
