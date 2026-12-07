using System.Diagnostics.CodeAnalysis;
using System.Text;
using Gooey.Platform;
using Gooey.Rendering;

namespace Gooey.Benchmarks;

/// <summary>A font system with one monospace font, so that the benchmarks measure layout and not what the fonts of an operating system cost.</summary>
public sealed class BenchmarkFonts : IFontSystem
{
    /// <summary>The family of the only font.</summary>
    public const string Family = "Benchmark Mono";

    /// <summary>The face of the only font. Every printable ASCII character is one glyph that advances half an em.</summary>
    private static readonly FontFace _face = new(Family, new FontFile("benchmark-mono.fake", 0), 1000, 800, -200);

    /// <summary>Gets the font system.</summary>
    public static BenchmarkFonts Shared { get; } = new();

    /// <inheritdoc/>
    public bool TryFindFace(string family, [NotNullWhen(true)] out FontFace? face)
    {
        face = family == Family ? _face : null;

        return face is not null;
    }

    /// <inheritdoc/>
    public bool HasGlyph(FontFace face, Rune character) => character.Value is >= 0x20 and < 0x7F;

    /// <inheritdoc/>
    public int Shape(FontFace face, float size, ReadOnlySpan<char> text, Span<Glyph> glyphs, out float advance, out Rect ink)
    {
        var scale = size / face.UnitsPerEm;
        var count = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            if (count < glyphs.Length)
                glyphs[count] = new Glyph(HasGlyph(face, rune) ? (ushort)rune.Value : (ushort)0, count * 500f * scale, 0f);

            count++;
        }

        advance = count * 500f * scale;
        ink = count == 0 ? default : new Rect(0f, -face.Ascender * scale, advance, (face.Ascender - face.Descender) * scale);

        return count;
    }
}
