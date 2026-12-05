using System.Text;

namespace Gooey;

/// <summary>Tells which grapheme clusters are shown as emoji, in color, and not as text, by the rules of Unicode Technical Standard 51.</summary>
internal static class EmojiPresentation
{
    /// <summary>The variation selector that asks for text presentation.</summary>
    private const int TextSelector = 0xFE0E;

    /// <summary>The variation selector that asks for emoji presentation.</summary>
    private const int EmojiSelector = 0xFE0F;

    /// <summary>The first code point with the <c>Emoji_Presentation</c> property.</summary>
    private const int FirstEmoji = 0x231A;

    /// <summary>The first and last code point of each range with the <c>Emoji_Presentation</c> property of Unicode 17, in ascending order.</summary>
    private static ReadOnlySpan<int> Ranges =>
    [
        0x231A, 0x231B, 0x23E9, 0x23EC, 0x23F0, 0x23F0, 0x23F3, 0x23F3, 0x25FD, 0x25FE, 0x2614, 0x2615, 0x2648, 0x2653,
        0x267F, 0x267F, 0x2693, 0x2693, 0x26A1, 0x26A1, 0x26AA, 0x26AB, 0x26BD, 0x26BE, 0x26C4, 0x26C5, 0x26CE, 0x26CE,
        0x26D4, 0x26D4, 0x26EA, 0x26EA, 0x26F2, 0x26F3, 0x26F5, 0x26F5, 0x26FA, 0x26FA, 0x26FD, 0x26FD, 0x2705, 0x2705,
        0x270A, 0x270B, 0x2728, 0x2728, 0x274C, 0x274C, 0x274E, 0x274E, 0x2753, 0x2755, 0x2757, 0x2757, 0x2795, 0x2797,
        0x27B0, 0x27B0, 0x27BF, 0x27BF, 0x2B1B, 0x2B1C, 0x2B50, 0x2B50, 0x2B55, 0x2B55,
        0x1F004, 0x1F004, 0x1F0CF, 0x1F0CF, 0x1F18E, 0x1F18E, 0x1F191, 0x1F19A, 0x1F1E6, 0x1F1FF, 0x1F201, 0x1F201,
        0x1F21A, 0x1F21A, 0x1F22F, 0x1F22F, 0x1F232, 0x1F236, 0x1F238, 0x1F23A, 0x1F250, 0x1F251, 0x1F300, 0x1F320,
        0x1F32D, 0x1F335, 0x1F337, 0x1F37C, 0x1F37E, 0x1F393, 0x1F3A0, 0x1F3CA, 0x1F3CF, 0x1F3D3, 0x1F3E0, 0x1F3F0,
        0x1F3F4, 0x1F3F4, 0x1F3F8, 0x1F43E, 0x1F440, 0x1F440, 0x1F442, 0x1F4FC, 0x1F4FF, 0x1F53D, 0x1F54B, 0x1F54E,
        0x1F550, 0x1F567, 0x1F57A, 0x1F57A, 0x1F595, 0x1F596, 0x1F5A4, 0x1F5A4, 0x1F5FB, 0x1F64F, 0x1F680, 0x1F6C5,
        0x1F6CC, 0x1F6CC, 0x1F6D0, 0x1F6D2, 0x1F6D5, 0x1F6D8, 0x1F6DC, 0x1F6DF, 0x1F6EB, 0x1F6EC, 0x1F6F4, 0x1F6FC,
        0x1F7E0, 0x1F7EB, 0x1F7F0, 0x1F7F0, 0x1F90C, 0x1F93A, 0x1F93C, 0x1F945, 0x1F947, 0x1F9FF, 0x1FA70, 0x1FA7C,
        0x1FA80, 0x1FA8A, 0x1FA8E, 0x1FAC6, 0x1FAC8, 0x1FAC8, 0x1FACD, 0x1FADC, 0x1FADF, 0x1FAEA, 0x1FAEF, 0x1FAF8,
    ];

    /// <summary>Gets whether a line may hold a cluster shown as emoji, at the cost of one scan for a line of Latin text.</summary>
    /// <param name="text">The line.</param>
    /// <returns><see langword="false"/> when no cluster of the line is shown as emoji.</returns>
    public static bool MayAppearIn(ReadOnlySpan<char> text)
    {
        // Every such cluster holds an emoji of its own or the emoji selector, and none of those is below the first emoji.
        // A plain loop, because the generic range search of the runtime allocates until the JIT has optimized it.
        var first = 0;
        while (first < text.Length && text[first] < FirstEmoji)
            first++;

        foreach (var character in text[first..].EnumerateRunes())
        {
            if (character.Value == EmojiSelector || IsEmojiByDefault(character.Value))
                return true;
        }

        return false;
    }

    /// <summary>Gets whether a grapheme cluster is shown as emoji.</summary>
    /// <param name="cluster">The cluster, in UTF-16.</param>
    /// <returns>
    /// <see langword="true"/> for an emoji that is shown in color unless asked otherwise, for a character followed by the
    /// emoji variation selector, such as a keycap, and for a sequence that holds such an emoji, such as a flag, a skin tone
    /// or a joined family; <see langword="false"/> when the text variation selector follows the first character.
    /// </returns>
    public static bool Applies(ReadOnlySpan<char> cluster)
    {
        Rune.DecodeFromUtf16(cluster, out var first, out var length);
        if (length < cluster.Length)
        {
            if (cluster[length] == TextSelector)
                return false;

            if (cluster[length] == EmojiSelector && TakesEmojiSelector(first.Value))
                return true;
        }

        foreach (var character in cluster.EnumerateRunes())
        {
            if (IsEmojiByDefault(character.Value))
                return true;
        }

        return false;
    }

    /// <summary>Gets whether a character may be an emoji that the emoji variation selector asks for.</summary>
    /// <param name="character">The code point.</param>
    /// <returns><see langword="true"/> for the keycap bases, the copyright and registered signs, and the ranges of symbols and emoji.</returns>
    private static bool TakesEmojiSelector(int character) =>
        character is '#' or '*' or (>= '0' and <= '9') or 0xA9 or 0xAE or (>= 0x203C and <= 0x3299) or >= 0x1F000;

    /// <summary>Gets whether a character has the <c>Emoji_Presentation</c> property.</summary>
    /// <param name="character">The code point.</param>
    /// <returns><see langword="true"/> when the character is shown in color unless a selector asks for text.</returns>
    private static bool IsEmojiByDefault(int character)
    {
        // Chinese, Japanese and Korean text lies in the gap, and so is answered without a search.
        if (character is < FirstEmoji or (> 0x2B55 and < 0x1F004))
            return false;

        // Searches for the number of bounds at or below the character, which is odd inside a range.
        var ranges = Ranges;
        var low = 0;
        var high = ranges.Length;
        while (low < high)
        {
            var middle = (low + high) >>> 1;
            if (ranges[middle] <= character)
                low = middle + 1;
            else
                high = middle;
        }

        return (low & 1) == 1 || (low > 0 && ranges[low - 1] == character);
    }
}
