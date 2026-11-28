namespace ChatListSpike.A;

/// <summary>
/// PROTOTYPE. Element data as structs of arrays, addressed by integer message ID (ADR-0003).
/// Shaped glyphs live in one ring arena that is overwritten oldest first, so shaping never allocates.
/// </summary>
public sealed class ElementStore
{
    public const int ArenaCapacity = 1 << 20;

    public readonly int[] Top = new int[Scenario.MessageCount];
    public readonly int[] FirstLine = new int[Scenario.MessageCount];
    public readonly int[] LineCount = new int[Scenario.MessageCount];
    public readonly long[] GlyphStart = new long[Scenario.MessageCount];
    public readonly float[] TextWidth = new float[Scenario.MessageCount];
    public readonly int[] LineCharStart;
    public readonly int[] LineCharLength;
    public readonly int[] LineGlyphCount;
    public readonly char[] Text;
    public readonly ushort[] ArenaGlyph = new ushort[ArenaCapacity];
    public readonly float[] ArenaX = new float[ArenaCapacity];

    private long _written;

    /// <summary>Creates the store and fills it with all generated messages.</summary>
    public ElementStore()
    {
        var totalLines = 0;
        for (var id = 0; id < Scenario.MessageCount; id++)
            totalLines += MessageSource.LineCount(id);

        LineCharStart = new int[totalLines];
        LineCharLength = new int[totalLines];
        LineGlyphCount = new int[totalLines];
        var text = new char[totalLines * 48];
        Span<char> scratch = stackalloc char[MessageSource.MaxLineLength];
        var line = 0;
        var chars = 0;
        var top = 0;

        for (var id = 0; id < Scenario.MessageCount; id++)
        {
            var count = MessageSource.LineCount(id);
            Top[id] = top;
            FirstLine[id] = line;
            LineCount[id] = count;
            GlyphStart[id] = long.MinValue / 2;
            top += Scenario.MessageHeight(count) + Scenario.Gap;

            for (var j = 0; j < count; j++, line++)
            {
                var length = MessageSource.WriteLine(id, j, scratch);
                if (chars + length > text.Length)
                    Array.Resize(ref text, text.Length * 2);

                scratch[..length].CopyTo(text.AsSpan(chars));
                LineCharStart[line] = chars;
                LineCharLength[line] = length;
                chars += length;
            }
        }

        Text = text;
        ContentHeight = top;
    }

    /// <summary>Gets the total height of all messages, in pixels.</summary>
    public int ContentHeight { get; }

    /// <summary>Gets the last message whose top is at or above <paramref name="offset"/>.</summary>
    public int FirstVisible(int offset)
    {
        var low = 0;
        var high = Scenario.MessageCount - 1;
        while (low < high)
        {
            var middle = (low + high + 1) >> 1;
            if (Top[middle] <= offset)
                low = middle;
            else
                high = middle - 1;
        }

        return low;
    }

    /// <summary>Shapes the message into the arena unless its glyphs are still there; returns the arena index of its first glyph.</summary>
    public int EnsureShaped(int id, Shaper shaper)
    {
        if (_written <= GlyphStart[id] + ArenaCapacity)
            return (int)(GlyphStart[id] % ArenaCapacity);

        var first = FirstLine[id];
        var count = LineCount[id];
        var reserve = 0;
        for (var j = 0; j < count; j++)
            reserve += LineCharLength[first + j];

        var index = (int)(_written % ArenaCapacity);
        if (index + reserve > ArenaCapacity)
        {
            _written += ArenaCapacity - index;
            index = 0;
        }

        var start = _written;
        var used = 0;
        var width = 0f;
        for (var j = 0; j < count; j++)
        {
            var line = first + j;
            var text = Text.AsSpan(LineCharStart[line], LineCharLength[line]);
            var glyphs = shaper.Shape(text, ArenaGlyph.AsSpan(index + used), ArenaX.AsSpan(index + used), out var lineWidth);
            LineGlyphCount[line] = glyphs;
            used += glyphs;
            width = MathF.Max(width, lineWidth);
        }

        GlyphStart[id] = start;
        TextWidth[id] = MathF.Ceiling(width);
        _written = start + used;
        return index;
    }
}
