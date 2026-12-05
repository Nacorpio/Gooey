using System.Diagnostics.CodeAnalysis;
using System.Runtime.Versioning;
using System.Text;
using Gooey;
using Gooey.Platform;
using Gooey.Platform.Windows;
using Gooey.Rendering;
using HarfBuzzSharp;
using HarfBuzzBuffer = HarfBuzzSharp.Buffer;
using HarfBuzzFont = HarfBuzzSharp.Font;

/// <summary>
/// The fonts of Windows, and the color font <c>Gooey Test Emoji</c> from the file the tests carry, which
/// <c>Fonts/build-test-emoji-font.py</c> builds, shaped with HarfBuzz.
/// </summary>
[SupportedOSPlatform("windows10.0.19045")]
public sealed class TestEmojiFontSystem : IFontSystem, IDisposable
{
    /// <summary>The family name of the color font of the tests.</summary>
    public const string Family = "Gooey Test Emoji";

    /// <summary>The face of the color font of the tests.</summary>
    private readonly FontFace _face;

    /// <summary>The HarfBuzz font of <see cref="_face"/>.</summary>
    private readonly HarfBuzzFont _font;

    /// <summary>Opens the color font of the tests.</summary>
    public TestEmojiFontSystem()
    {
        // The font system of Windows loads the HarfBuzz library of the app, which the calls below then use.
        WindowsFontSystem.Shared.TryFindFace("Segoe UI", out _);

        var path = Path.Combine(AppContext.BaseDirectory, "Fonts", "GooeyTestEmoji.ttf");
        using var blob = Blob.FromFile(path);
        using var face = new Face(blob, 0);
        _font = new HarfBuzzFont(face);
        _face = new FontFace(Family, new FontFile(path, 0), face.UnitsPerEm, 800, -200) { HasColorGlyphs = true };
    }

    /// <inheritdoc/>
    public bool TryFindFace(string family, [NotNullWhen(true)] out FontFace? face)
    {
        if (family != Family)
            return WindowsFontSystem.Shared.TryFindFace(family, out face);

        face = _face;

        return true;
    }

    /// <inheritdoc/>
    public bool HasGlyph(FontFace face, Rune character) =>
        face != _face ? WindowsFontSystem.Shared.HasGlyph(face, character) : _font.TryGetNominalGlyph(character.Value, out var glyph) && glyph != 0;

    /// <inheritdoc/>
    public int Shape(FontFace face, float size, ReadOnlySpan<char> text, Span<Glyph> glyphs, out float advance, out Rect ink)
    {
        if (face != _face)
            return WindowsFontSystem.Shared.Shape(face, size, text, glyphs, out advance, out ink);

        using var buffer = new HarfBuzzBuffer();
        buffer.AddUtf16(text);
        buffer.GuessSegmentProperties();
        _font.Shape(buffer);

        var infos = buffer.GetGlyphInfoSpan();
        var positions = buffer.GetGlyphPositionSpan();
        var scale = size / face.UnitsPerEm;
        var pen = 0;
        var bounds = default(Rect);
        for (var i = 0; i < infos.Length; i++)
        {
            if (infos.Length <= glyphs.Length)
                glyphs[i] = new Glyph((ushort)infos[i].Codepoint, (pen + positions[i].XOffset) * scale, -positions[i].YOffset * scale);

            if (_font.TryGetGlyphExtents(infos[i].Codepoint, out var extents) && extents.Width != 0 && extents.Height != 0)
            {
                var glyph = new Rect((pen + positions[i].XOffset + extents.XBearing) * scale, -(positions[i].YOffset + extents.YBearing) * scale,
                    extents.Width * scale, -extents.Height * scale);
                bounds = bounds.Width == 0f ? glyph : Union(bounds, glyph);
            }

            pen += positions[i].XAdvance;
        }

        advance = pen * scale;
        ink = bounds;

        return infos.Length;
    }

    /// <inheritdoc/>
    public void Dispose() => _font.Dispose();

    /// <summary>Helper: gets the smallest rectangle that holds two others.</summary>
    /// <param name="a">The first rectangle.</param>
    /// <param name="b">The second rectangle.</param>
    /// <returns>The union.</returns>
    private static Rect Union(Rect a, Rect b)
    {
        var left = Math.Min(a.X, b.X);
        var top = Math.Min(a.Y, b.Y);

        return new Rect(left, top, Math.Max(a.X + a.Width, b.X + b.Width) - left, Math.Max(a.Y + a.Height, b.Y + b.Height) - top);
    }
}
