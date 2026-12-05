using Gooey.Rendering;

namespace Gooey;

/// <summary>Shaped stretches of a Text in logical order, with their glyphs and face runs one after another in two arrays.</summary>
/// <remarks>
/// <para>Only the end of the list changes, so cutting it and appending to it again keeps what comes before and reuses the arrays.</para>
/// </remarks>
internal sealed class TextSegments
{
    /// <summary>The segments, at least <see cref="Count"/> long.</summary>
    public TextSegment[] Items = [];

    /// <summary>The glyphs of the segments, each placed from the pen position of its segment and a baseline of zero.</summary>
    public Glyph[] Glyphs = [];

    /// <summary>The face runs of the segments.</summary>
    public FaceRun[] Runs = [];

    /// <summary>Gets the number of segments.</summary>
    public int Count { get; private set; }

    /// <summary>Gets the number of glyphs of every segment together.</summary>
    public int GlyphCount { get; private set; }

    /// <summary>Gets the number of face runs of every segment together.</summary>
    public int RunCount { get; private set; }

    /// <summary>Adds a segment whose glyphs and face runs were written at <see cref="GlyphCount"/> and <see cref="RunCount"/>.</summary>
    /// <param name="segment">The segment.</param>
    public void Add(in TextSegment segment)
    {
        if (Count == Items.Length)
            Array.Resize(ref Items, Math.Max(Count * 2, 1));

        Items[Count++] = segment;
        GlyphCount += segment.GlyphCount;
        RunCount += segment.RunCount;
    }

    /// <summary>Removes a segment and every segment after it.</summary>
    /// <param name="count">The number of segments to keep.</param>
    public void Truncate(int count)
    {
        if (count >= Count)
            return;

        GlyphCount = Items[count].GlyphStart;
        RunCount = Items[count].RunStart;
        Array.Clear(Items, count, Count - count);
        Count = count;
    }
}
