namespace ChatListSpike;

/// <summary>PROTOTYPE. Generates the same deterministic messages for both variants, one line at a time.</summary>
public static class MessageSource
{
    public const int MaxLineLength = 72;

    private static readonly string[] _words =
    [
        "the", "a", "message", "chat", "frame", "render", "quick", "brown", "fox", "jumps", "over", "lazy", "dog",
        "hello", "world", "agent", "tool", "call", "result", "error", "retry", "token", "stream", "window", "layout",
        "glyph", "atlas", "shader", "buffer", "scroll", "list", "virtual", "element", "budget", "latency", "office",
        "AV", "Wave", "Typography", "affine", "flow", "!", "?", "and", "of", "to", "in", "is", "for", "with", "that",
        "2026", "v11", "ok", "sure,", "thanks.", "see", "above", "below", "build", "test", "deploy", "merged", "PR",
    ];

    /// <summary>Gets the number of lines of a message, from 1 to 10.</summary>
    public static int LineCount(int id) => 1 + (int)(Hash((uint)id, 0x9E3779B9u) % 10);

    /// <summary>Writes one line of a message into <paramref name="destination"/> and returns its length.</summary>
    public static int WriteLine(int id, int line, Span<char> destination)
    {
        var state = Hash((uint)id, (uint)line + 1);
        var wordCount = 3 + (int)(state % 10);
        var length = 0;

        for (var i = 0; i < wordCount; i++)
        {
            state = Hash(state, (uint)i);
            var word = _words[state % (uint)_words.Length];
            if (length + word.Length + 1 > MaxLineLength)
                break;

            if (length > 0)
                destination[length++] = ' ';
            word.CopyTo(destination[length..]);
            length += word.Length;
        }

        return length;
    }

    private static uint Hash(uint a, uint b)
    {
        var x = a * 0x85EBCA6Bu ^ b * 0xC2B2AE35u;
        x ^= x >> 16;
        x *= 0x7FEB352Du;
        x ^= x >> 15;
        x *= 0x846CA68Bu;
        x ^= x >> 16;
        return x;
    }
}
