using System.Runtime.Versioning;
using Gooey;
using Gooey.Platform;
using Gooey.Platform.Windows;
using Gooey.Rendering;

/// <summary>Tests the ink the font system of Windows measures for color glyphs, by which Damage is tracked.</summary>
[SupportedOSPlatform("windows10.0.19045")]
public sealed class ColorGlyphInkTests
{
    /// <summary>Checks that the ink holds the layers Gooey draws, also where the font has a smaller <c>COLR</c> version 1 paint for the glyph.</summary>
    [Test]
    public async Task The_ink_holds_every_layer_of_a_color_glyph_that_also_has_a_smaller_paint()
    {
        var fonts = new WindowsFontSystem();
        fonts.TryFindFace("Segoe UI", out _);
        var face = fonts.Open("Gooey Test Layers", new FontFile(Path.Combine(AppContext.BaseDirectory, "Fonts", "GooeyTestLayers.ttf"), 0));

        fonts.Shape(face, 1000f, "😀", new Glyph[1], out _, out var ink);

        await Assert.That(face.HasColorGlyphs).IsTrue();
        await Assert.That(ink).IsEqualTo(new Rect(0f, -800f, 1000f, 1000f));
    }
}
