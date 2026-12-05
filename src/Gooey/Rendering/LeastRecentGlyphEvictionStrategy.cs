namespace Gooey.Rendering;

/// <summary>The default <see cref="IGlyphEvictionStrategy"/>: the glyphs drawn longest ago leave first.</summary>
/// <remarks>
/// <para>
/// Of the stretches of adjacent rows that are tall enough, it picks the one whose most recently drawn row is oldest.
/// Among equally old ones it picks the lowest in height, and of those the topmost. Rows that hold no glyph count as
/// older than any other.
/// </para>
/// </remarks>
public sealed class LeastRecentGlyphEvictionStrategy : IGlyphEvictionStrategy
{
    /// <summary>The shared instance, which keeps no state.</summary>
    public static readonly LeastRecentGlyphEvictionStrategy Default = new();

    /// <inheritdoc/>
    public bool TrySelectRows(ReadOnlySpan<GlyphAtlasRow> rows, int height, out int first, out int count)
    {
        first = 0;
        count = 0;
        var bestAge = 0L;
        var bestHeight = 0;
        for (var start = 0; start < rows.Length; start++)
        {
            var age = long.MaxValue;
            var total = 0;
            for (var end = start; end < rows.Length && !rows[end].IsInUse; end++)
            {
                age = Math.Min(age, rows[end].Age);
                total += rows[end].Height;
                if (total < height)
                    continue;

                if (count == 0 || age > bestAge || (age == bestAge && total < bestHeight))
                    (first, count, bestAge, bestHeight) = (start, end - start + 1, age, total);

                break;
            }
        }

        return count > 0;
    }
}
