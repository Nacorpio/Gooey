using System.Buffers;
using System.Globalization;
using System.Text;
using Gooey.Platform;
using Gooey.Rendering;

namespace Gooey;

/// <summary>Shapes the text of one window, a stretch of a line at a time, drawing the characters the font of a line lacks, and its emoji, from fallback fonts (ADR-0020).</summary>
/// <remarks>
/// <para>
/// A stretch is first shaped whole with its own font. Only when that gives a missing glyph, or the line may hold emoji and
/// its font is not a color font, is the line split into stretches of grapheme clusters that one font draws, and each
/// stretch shaped with its font. The font found for a single character is kept, so reshaping allocates nothing once the
/// fonts are found.
/// </para>
/// <para>
/// A line belongs to one UI thread, as its window does.
/// </para>
/// </remarks>
/// <param name="fonts">The font system that finds and shapes.</param>
internal sealed class TextShaper(IFontSystem fonts)
{
    /// <summary>The face that draws each single-character cluster looked for so far, by the font of its line.</summary>
    private readonly Dictionary<(FontFace Face, int Character), FontFace> _found = [];

    /// <summary>The stretches of the line being shaped, reused from line to line.</summary>
    private Stretch[] _stretches = new Stretch[8];

    /// <summary>Gets or sets the Strategy that decides where lines may end. The default is <see cref="UnicodeLineBreaker.Default"/>.</summary>
    public ILineBreaker LineBreaker { get; set; } = UnicodeLineBreaker.Default;

    /// <summary>Gets or sets the Strategy that chooses the fallback families. The default is <see cref="FontFallbackChain.Default"/>.</summary>
    public IFontFallbackStrategy Fallback
    {
        get;
        set
        {
            field = value;
            _found.Clear();
        }
    } = FontFallbackChain.Default;

    /// <summary>Shapes a stretch of a line into glyphs placed from a pen position and a baseline of zero.</summary>
    /// <param name="face">The font face of the line.</param>
    /// <param name="size">The em size, in physical pixels.</param>
    /// <param name="text">The text, in logical order.</param>
    /// <param name="glyphs">The destination of the glyphs, left to right, which is replaced by a longer array when it is too short.</param>
    /// <param name="glyphStart">The index of the first glyph to write.</param>
    /// <param name="runs">The destination of the stretches of glyphs of one face each, which is replaced by a longer array when it is too short.</param>
    /// <param name="runStart">The index of the first run to write.</param>
    /// <returns>What the text measures, and how many glyphs and runs it has.</returns>
    public ShapedLine Shape(FontFace face, float size, ReadOnlySpan<char> text, ref Glyph[] glyphs, int glyphStart, ref FaceRun[] runs, int runStart)
    {
        var count = ShapeAt(face, size, text, ref glyphs, glyphStart, out var advance, out var ink);
        if (HasMissingGlyph(glyphs.AsSpan(glyphStart, count)) || (!face.HasColorGlyphs && EmojiPresentation.MayAppearIn(text)))
        {
            var stretches = Split(face, text);
            if (stretches > 1 || !ReferenceEquals(_stretches[0].Face, face))
                return ShapeStretches(face, size, text, stretches, ref glyphs, glyphStart, ref runs, runStart);
        }

        Reserve(ref runs, runStart + 1);
        runs[runStart] = new FaceRun(face, count);
        var scale = size / face.UnitsPerEm;

        return new ShapedLine(count, 1, advance, ink, face.Ascender * size / face.UnitsPerEm, (face.Ascender - face.Descender) * scale);
    }

    /// <summary>Grows an array of runs to a length, doubling it so that text that grows seldom needs a new one.</summary>
    /// <param name="runs">The array.</param>
    /// <param name="length">The length it needs.</param>
    private static void Reserve(ref FaceRun[] runs, int length)
    {
        if (runs.Length < length)
            Array.Resize(ref runs, Math.Max(length, runs.Length * 2));
    }

    /// <summary>Gets whether shaping left a character without a glyph.</summary>
    /// <param name="glyphs">The shaped glyphs.</param>
    /// <returns><see langword="true"/> when one of them is the missing-glyph box.</returns>
    private static bool HasMissingGlyph(ReadOnlySpan<Glyph> glyphs)
    {
        foreach (var glyph in glyphs)
        {
            if (glyph.Id == 0)
                return true;
        }

        return false;
    }

    /// <summary>Gets whether text is written from right to left, which its first letter decides, as it decides how HarfBuzz shapes it.</summary>
    /// <param name="text">The line.</param>
    /// <returns><see langword="true"/> when the first letter belongs to a right-to-left script.</returns>
    internal static bool IsRightToLeft(ReadOnlySpan<char> text)
    {
        foreach (var rune in text.EnumerateRunes())
        {
            if (Rune.IsLetter(rune))
                return rune.Value is (>= 0x0590 and <= 0x08FF) or (>= 0xFB1D and <= 0xFDFF) or (>= 0xFE70 and <= 0xFEFF)
                    or (>= 0x10800 and <= 0x10FFF) or (>= 0x1E800 and <= 0x1EFFF);
        }

        return false;
    }

    /// <summary>Gets whether a font is expected to have a glyph for a character: not for one that only steers shaping, such as a control, a joiner or a variation selector.</summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> when the character decides which font draws its cluster.</returns>
    private static bool NeedsGlyph(Rune character) =>
        Rune.GetUnicodeCategory(character) is not (UnicodeCategory.Control or UnicodeCategory.Format)
        && character.Value is not (0x034F or (>= 0x180B and <= 0x180F) or (>= 0xFE00 and <= 0xFE0F) or (>= 0xE0100 and <= 0xE01EF));

    /// <summary>Shapes text with one face into an array from an offset, growing the array when it is too short.</summary>
    /// <param name="face">The font face.</param>
    /// <param name="size">The em size, in physical pixels.</param>
    /// <param name="text">The text.</param>
    /// <param name="glyphs">The destination.</param>
    /// <param name="offset">The index of the first glyph to write.</param>
    /// <param name="advance">The width of the text, in physical pixels.</param>
    /// <param name="ink">The rectangle that holds the ink of the text.</param>
    /// <returns>The number of glyphs.</returns>
    private int ShapeAt(FontFace face, float size, ReadOnlySpan<char> text, ref Glyph[] glyphs, int offset, out float advance, out Rect ink)
    {
        var count = fonts.Shape(face, size, text, glyphs.AsSpan(offset), out advance, out ink);
        if (count > glyphs.Length - offset)
        {
            // A Text that grows, such as a streamed reply, would otherwise get a new array for every token.
            Array.Resize(ref glyphs, Math.Max(offset + count, glyphs.Length * 2));
            count = fonts.Shape(face, size, text, glyphs.AsSpan(offset), out advance, out ink);
        }

        return count;
    }

    /// <summary>Splits a line into the stretches of grapheme clusters that one face draws, which are kept in <see cref="_stretches"/>.</summary>
    /// <param name="face">The font face of the line.</param>
    /// <param name="text">The line.</param>
    /// <returns>The number of stretches, in logical order.</returns>
    private int Split(FontFace face, ReadOnlySpan<char> text)
    {
        var count = 0;
        for (var start = 0; start < text.Length;)
        {
            var length = StringInfo.GetNextTextElementLength(text[start..]);
            var found = FindFaceFor(face, text.Slice(start, length));
            if (count > 0 && ReferenceEquals(_stretches[count - 1].Face, found))
            {
                _stretches[count - 1].Length += length;
            }
            else
            {
                if (count == _stretches.Length)
                    Array.Resize(ref _stretches, count * 2);

                _stretches[count++] = new Stretch { Face = found, Start = start, Length = length };
            }

            start += length;
        }

        return count;
    }

    /// <summary>Shapes each stretch of a line with its face, one after another, and measures the line with every face it uses.</summary>
    /// <param name="face">The font face of the line.</param>
    /// <param name="size">The em size, in physical pixels.</param>
    /// <param name="text">The line.</param>
    /// <param name="count">The number of stretches.</param>
    /// <param name="glyphs">The destination of the glyphs.</param>
    /// <param name="glyphStart">The index of the first glyph to write.</param>
    /// <param name="runs">The destination of the runs.</param>
    /// <param name="runStart">The index of the first run to write.</param>
    /// <returns>The line.</returns>
    private ShapedLine ShapeStretches(FontFace face, float size, ReadOnlySpan<char> text, int count, ref Glyph[] glyphs, int glyphStart, ref FaceRun[] runs, int runStart)
    {
        Reserve(ref runs, runStart + count);

        // The line keeps the room of its own font even where fallback fonts draw all of it, and grows for a taller one.
        var ascent = face.Ascender * size / face.UnitsPerEm;
        var descent = -face.Descender * size / face.UnitsPerEm;
        var isRightToLeft = IsRightToLeft(text);
        var total = 0;
        var pen = 0f;
        var left = float.PositiveInfinity;
        var top = float.PositiveInfinity;
        var right = float.NegativeInfinity;
        var bottom = float.NegativeInfinity;
        for (var i = 0; i < count; i++)
        {
            var stretch = _stretches[isRightToLeft ? count - 1 - i : i];
            var shaped = ShapeAt(stretch.Face, size, text.Slice(stretch.Start, stretch.Length), ref glyphs, glyphStart + total, out var advance, out var ink);
            foreach (ref var glyph in glyphs.AsSpan(glyphStart + total, shaped))
                glyph = glyph with { X = pen + glyph.X };

            if (ink.Width > 0f && ink.Height > 0f)
            {
                left = Math.Min(left, pen + ink.X);
                top = Math.Min(top, ink.Y);
                right = Math.Max(right, pen + ink.X + ink.Width);
                bottom = Math.Max(bottom, ink.Y + ink.Height);
            }

            ascent = Math.Max(ascent, stretch.Face.Ascender * size / stretch.Face.UnitsPerEm);
            descent = Math.Max(descent, -stretch.Face.Descender * size / stretch.Face.UnitsPerEm);
            runs[runStart + i] = new FaceRun(stretch.Face, shaped);
            total += shaped;
            pen += advance;
        }

        var whole = left > right ? default : new Rect(left, top, right - left, bottom - top);

        return new ShapedLine(total, count, pen, whole, ascent, ascent + descent);
    }

    /// <summary>Finds the face that draws a grapheme cluster, and keeps the answer for a cluster of one character.</summary>
    /// <param name="face">The font face of the line.</param>
    /// <param name="cluster">The cluster.</param>
    /// <returns>The face, which is <paramref name="face"/> when no font has the cluster.</returns>
    private FontFace FindFaceFor(FontFace face, ReadOnlySpan<char> cluster)
    {
        if (Rune.DecodeFromUtf16(cluster, out var character, out var length) != OperationStatus.Done || length != cluster.Length)
            return Resolve(face, cluster);

        if (!_found.TryGetValue((face, character.Value), out var found))
        {
            found = Resolve(face, cluster);
            _found.Add((face, character.Value), found);
        }

        return found;
    }

    /// <summary>
    /// Finds the face that draws a grapheme cluster: the font of the line, else the first family of the Strategy that has
    /// the whole cluster. A cluster shown as emoji takes a color font that has it before any font that has it in one color.
    /// </summary>
    /// <param name="face">The font face of the line.</param>
    /// <param name="cluster">The cluster.</param>
    /// <returns>The face. When no font has the whole cluster, the first that has its first character, and else <paramref name="face"/>.</returns>
    private FontFace Resolve(FontFace face, ReadOnlySpan<char> cluster)
    {
        var isEmoji = EmojiPresentation.Applies(cluster);
        var covers = Covers(face, cluster, out var first, out var needed);
        if (covers && (!isEmoji || face.HasColorGlyphs))
            return face;

        var families = Fallback.SelectFamilies(cluster, face);
        if (isEmoji && FindCovering(families, cluster, colorOnly: true) is { } color)
            return color;

        if (covers)
            return face;

        if (FindCovering(families, cluster, colorOnly: false) is { } whole)
            return whole;

        if (isEmoji)
        {
            if (face.HasColorGlyphs && fonts.HasGlyph(face, first))
                return face;

            if (FindWithCharacter(families, first, colorOnly: true) is { } partial)
                return partial;
        }

        if (needed == 1 || fonts.HasGlyph(face, first))
            return face;

        return FindWithCharacter(families, first, colorOnly: false) ?? face;
    }

    /// <summary>Finds the face of the first family that has every character of a cluster.</summary>
    /// <param name="families">The families, in the order they are tried.</param>
    /// <param name="cluster">The cluster.</param>
    /// <param name="colorOnly">Whether only color fonts count.</param>
    /// <returns>The face, or <see langword="null"/> when no family qualifies.</returns>
    private FontFace? FindCovering(IReadOnlyList<string> families, ReadOnlySpan<char> cluster, bool colorOnly)
    {
        for (var i = 0; i < families.Count; i++)
        {
            if (fonts.TryFindFace(families[i], out var candidate) && (!colorOnly || candidate.HasColorGlyphs) && Covers(candidate, cluster, out _, out _))
                return candidate;
        }

        return null;
    }

    /// <summary>Finds the face of the first family that has a character.</summary>
    /// <param name="families">The families, in the order they are tried.</param>
    /// <param name="character">The character.</param>
    /// <param name="colorOnly">Whether only color fonts count.</param>
    /// <returns>The face, or <see langword="null"/> when no family qualifies.</returns>
    private FontFace? FindWithCharacter(IReadOnlyList<string> families, Rune character, bool colorOnly)
    {
        for (var i = 0; i < families.Count; i++)
        {
            if (fonts.TryFindFace(families[i], out var candidate) && (!colorOnly || candidate.HasColorGlyphs) && fonts.HasGlyph(candidate, character))
                return candidate;
        }

        return null;
    }

    /// <summary>Gets whether a face has every character of a cluster that needs a glyph.</summary>
    /// <param name="face">The font face.</param>
    /// <param name="cluster">The cluster.</param>
    /// <param name="first">The first character that needs a glyph.</param>
    /// <param name="needed">The number of characters that need a glyph, counted up to the first the face lacks, and one more when others follow it.</param>
    /// <returns><see langword="true"/> when the face lacks none, as for a cluster of control characters alone.</returns>
    private bool Covers(FontFace face, ReadOnlySpan<char> cluster, out Rune first, out int needed)
    {
        first = default;
        needed = 0;
        var covers = true;
        foreach (var character in cluster.EnumerateRunes())
        {
            if (!NeedsGlyph(character))
                continue;

            if (needed++ == 0)
                first = character;

            covers = covers && fonts.HasGlyph(face, character);
            if (!covers && needed > 1)
                break;
        }

        return covers;
    }

    /// <summary>Adjacent grapheme clusters of a line that one face draws.</summary>
    private struct Stretch
    {
        /// <summary>The face that draws the clusters.</summary>
        public FontFace Face;

        /// <summary>The index of the first UTF-16 code unit in the line.</summary>
        public int Start;

        /// <summary>The number of UTF-16 code units.</summary>
        public int Length;
    }
}
