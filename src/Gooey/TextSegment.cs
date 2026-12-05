namespace Gooey;

/// <summary>One shaped stretch of a Text: what lies between two places where a line may end, or one grapheme cluster of a word that is too wide.</summary>
internal struct TextSegment
{
    /// <summary>The index of the first UTF-16 code unit in the content.</summary>
    public int Start;

    /// <summary>The index after the last UTF-16 code unit in the content.</summary>
    public int End;

    /// <summary>Whether a line must end after the segment.</summary>
    public bool IsMandatory;

    /// <summary>Whether the paragraph the segment belongs to is written from right to left.</summary>
    public bool IsParagraphRightToLeft;

    /// <summary>The index of the first glyph.</summary>
    public int GlyphStart;

    /// <summary>The number of glyphs.</summary>
    public int GlyphCount;

    /// <summary>The index of the first face run.</summary>
    public int RunStart;

    /// <summary>The number of face runs.</summary>
    public int RunCount;

    /// <summary>The index, from <see cref="GlyphStart"/>, of the first glyph of the spaces that end the segment.</summary>
    public int HangStart;

    /// <summary>The number of glyphs of the spaces that end the segment.</summary>
    public int HangCount;

    /// <summary>The width, the spaces that end the segment included.</summary>
    public float Advance;

    /// <summary>The width of the spaces that end the segment, which a line that ends there does not count.</summary>
    public float Hang;

    /// <summary>The distance from the top of the segment to its baseline.</summary>
    public float Ascent;

    /// <summary>The distance from the baseline to the bottom of the segment.</summary>
    public float Descent;

    /// <summary>A rectangle that holds the ink, from the pen position and baseline of zero.</summary>
    public Rect Ink;

    /// <summary>The grapheme clusters of the segment, each shaped on its own, once it was too wide for a line.</summary>
    public TextSegments? Atoms;

    /// <summary>Gets the width without the spaces that end the segment.</summary>
    public readonly float Visible => Advance - Hang;
}
