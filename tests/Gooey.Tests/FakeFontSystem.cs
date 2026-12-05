using System.Diagnostics.CodeAnalysis;
using System.Text;
using Gooey;
using Gooey.Platform;
using Gooey.Rendering;

/// <summary>
/// A font system with made-up fonts whose coverage and metrics a test knows exactly: every character is one glyph, whose
/// index is the low 16 bits of its code point, with the advance of its font, and ink that fills the advance from
/// ascender to descender.
/// </summary>
public sealed class FakeFontSystem : IFontSystem
{
    /// <summary>The installed fonts, by family.</summary>
    private readonly Dictionary<string, FakeFont> _fonts = [];

    /// <summary>The installed fonts, by face.</summary>
    private readonly Dictionary<FontFace, FakeFont> _faces = [];

    /// <summary>Gets the number of calls of <see cref="Shape"/>.</summary>
    public int ShapeCalls { get; private set; }

    /// <summary>Gets the number of calls of <see cref="HasGlyph"/>.</summary>
    public int GlyphQuestions { get; private set; }

    /// <summary>Installs a font.</summary>
    /// <param name="family">The family name.</param>
    /// <param name="covers">Whether the font has a glyph for a code point.</param>
    /// <param name="advance">The advance of every glyph, in thousandths of an em.</param>
    /// <param name="ascender">The ascender, in thousandths of an em.</param>
    /// <param name="descender">The descender, in thousandths of an em, which is zero or negative.</param>
    /// <param name="hasColorGlyphs">Whether the font is a color font, such as an emoji font.</param>
    /// <param name="isRightToLeft">Whether the font places its glyphs from the last character to the first, as shaping does for right-to-left text.</param>
    /// <returns>The font system.</returns>
    public FakeFontSystem Install(string family, Func<int, bool> covers, int advance, int ascender, int descender, bool hasColorGlyphs = false, bool isRightToLeft = false)
    {
        var face = new FontFace(family, new FontFile(family + ".fake", 0), 1000, ascender, descender) { HasColorGlyphs = hasColorGlyphs };
        var font = new FakeFont(face, covers, advance, isRightToLeft);
        _fonts.Add(family, font);
        _faces.Add(face, font);

        return this;
    }

    /// <inheritdoc/>
    public bool TryFindFace(string family, [NotNullWhen(true)] out FontFace? face)
    {
        face = _fonts.TryGetValue(family, out var font) ? font.Face : null;

        return face is not null;
    }

    /// <inheritdoc/>
    public bool HasGlyph(FontFace face, Rune character)
    {
        GlyphQuestions++;

        return _faces[face].Covers(character.Value);
    }

    /// <inheritdoc/>
    public int Shape(FontFace face, float size, ReadOnlySpan<char> text, Span<Glyph> glyphs, out float advance, out Rect ink)
    {
        ShapeCalls++;
        var font = _faces[face];
        var scale = size / face.UnitsPerEm;
        var count = 0;
        foreach (var _ in text.EnumerateRunes())
            count++;

        if (count <= glyphs.Length)
        {
            var i = 0;
            foreach (var rune in text.EnumerateRunes())
            {
                var place = font.IsRightToLeft ? count - 1 - i : i;
                glyphs[place] = new Glyph(font.Covers(rune.Value) ? (ushort)rune.Value : (ushort)0, place * font.Advance * scale, 0f);
                i++;
            }
        }

        advance = count * font.Advance * scale;
        ink = count == 0 ? default : new Rect(0f, -face.Ascender * scale, advance, (face.Ascender - face.Descender) * scale);

        return count;
    }

    /// <summary>One made-up font.</summary>
    /// <param name="Face">Its face.</param>
    /// <param name="Covers">Whether it has a glyph for a code point.</param>
    /// <param name="Advance">The advance of every glyph, in thousandths of an em.</param>
    /// <param name="IsRightToLeft">Whether it places its glyphs from the last character to the first.</param>
    private sealed record FakeFont(FontFace Face, Func<int, bool> Covers, int Advance, bool IsRightToLeft);
}
