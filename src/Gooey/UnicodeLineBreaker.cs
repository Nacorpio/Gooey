using System.Text;

namespace Gooey;

using Class = LineBreakClass;

/// <summary>Ends lines where Unicode Standard Annex 14 (UAX 14) allows, with the rules and data of Unicode 15.0.</summary>
/// <remarks>
/// <para>
/// Every rule of that version is applied, from LB1 to LB31, without tailoring. LB1 resolves ambiguous and unknown
/// characters to letters, small kana to characters that may not start a line, and the scripts written without spaces
/// whose words only a dictionary finds, such as Thai, Lao, Khmer and Burmese, to letters, so their lines end only at
/// spaces and inside words that do not fit. Characters added after Unicode 15.0 break as their code points did then.
/// </para>
/// <para>
/// The breaker keeps no state and allocates nothing.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var first = UnicodeLineBreaker.Default.FindNextBreak("well-known facts", 0); // 5, after the hyphen.
/// </code>
/// </example>
public sealed class UnicodeLineBreaker : ILineBreaker
{
    /// <summary>Gets the breaker every window starts with.</summary>
    public static UnicodeLineBreaker Default { get; } = new();

    /// <inheritdoc/>
    public LineBreak FindNextBreak(ReadOnlySpan<char> text, int start)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(start);

        if (start >= text.Length)
            return new LineBreak(text.Length, false);

        // No rule looks back past a place where a line may end, so the walk can start there as at the start of a text.
        Rune.DecodeFromUtf16(text[start..], out var rune, out var length);
        var raw = LineBreakTable.ClassOf(rune.Value);
        var previous = raw is Class.CombiningMark or Class.ZeroWidthJoiner ? Class.Alphabetic : raw;
        var beforeSpaces = previous;
        var beforePrevious = Class.Space;
        var afterJoiner = raw == Class.ZeroWidthJoiner;
        var indicators = previous == Class.RegionalIndicator ? 1 : 0;
        for (var i = start + length; i < text.Length; i += length)
        {
            Rune.DecodeFromUtf16(text[i..], out rune, out length);
            raw = LineBreakTable.ClassOf(rune.Value);
            var next = raw;
            if (previous is Class.MandatoryBreak or Class.LineFeed or Class.NextLine || (previous == Class.CarriageReturn && next != Class.LineFeed))
                return new LineBreak(i, true);

            // LB5 to LB7: no line ends before a break character, a space or a zero width space.
            if (next is not (Class.MandatoryBreak or Class.CarriageReturn or Class.LineFeed or Class.NextLine or Class.Space or Class.ZeroWidthSpace))
            {
                // LB8.
                if (beforeSpaces == Class.ZeroWidthSpace)
                    return new LineBreak(i, false);

                if (next is Class.CombiningMark or Class.ZeroWidthJoiner)
                {
                    // LB9 makes a mark part of what it follows, and LB10 makes one after spaces a letter.
                    if (previous != Class.Space)
                    {
                        afterJoiner = raw == Class.ZeroWidthJoiner;
                        continue;
                    }

                    next = Class.Alphabetic;
                }

                // LB8a keeps what follows a joiner.
                if (!afterJoiner && MayBreak(beforePrevious, previous, beforeSpaces, next, indicators))
                    return new LineBreak(i, false);
            }

            indicators = next == Class.RegionalIndicator ? indicators + 1 : 0;
            beforePrevious = previous;
            previous = next;
            if (next != Class.Space)
                beforeSpaces = next;

            afterJoiner = raw == Class.ZeroWidthJoiner;
        }

        return new LineBreak(text.Length, previous is Class.MandatoryBreak or Class.CarriageReturn or Class.LineFeed or Class.NextLine);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// <para>A place depends on the text before it and the code point after it, so only the last two code units of the unchanged beginning can move one.</para>
    /// </remarks>
    public int GetStableLength(ReadOnlySpan<char> text, int unchangedLength) => Math.Max(unchangedLength - 2, 0);

    /// <summary>Applies rules LB11 to LB31 to two characters that are no break character, combining mark or zero width space after it.</summary>
    /// <param name="beforePrevious">The class before <paramref name="previous"/>.</param>
    /// <param name="previous">The class before the place.</param>
    /// <param name="beforeSpaces">The class before the spaces that precede the place, which is <paramref name="previous"/> when it is no space.</param>
    /// <param name="next">The class after the place.</param>
    /// <param name="indicators">The number of regional indicators in a row that end at <paramref name="previous"/>.</param>
    /// <returns><see langword="true"/> when a line may end between the two.</returns>
    private static bool MayBreak(Class beforePrevious, Class previous, Class beforeSpaces, Class next, int indicators)
    {
        // LB11, LB12 and LB12a.
        if (next == Class.WordJoiner || previous is Class.WordJoiner or Class.Glue)
            return false;

        if (next == Class.Glue && previous is not (Class.Space or Class.BreakAfter or Class.Hyphen))
            return false;

        // LB13 to LB17.
        if (next is Class.Close or Class.CloseParenthesis or Class.Exclamation or Class.InfixSeparator or Class.Symbol)
            return false;

        if (IsOpen(beforeSpaces)
            || (beforeSpaces == Class.Quotation && IsOpen(next))
            || (beforeSpaces is Class.Close or Class.CloseParenthesis && next == Class.Nonstarter)
            || (beforeSpaces == Class.BreakBoth && next == Class.BreakBoth))
        {
            return false;
        }

        // LB18 to LB22.
        if (previous == Class.Space)
            return true;

        if (next == Class.Quotation || previous == Class.Quotation)
            return false;

        if (next == Class.Contingent || previous == Class.Contingent)
            return true;

        if (next is Class.BreakAfter or Class.Hyphen or Class.Nonstarter or Class.Inseparable || previous == Class.BreakBefore)
            return false;

        if (beforePrevious == Class.HebrewLetter && previous is Class.Hyphen or Class.BreakAfter)
            return false;

        if (previous == Class.Symbol && next == Class.HebrewLetter)
            return false;

        return !(previous switch
        {
            // LB23 to LB30b, by the class before the place.
            Class.Alphabetic or Class.HebrewLetter => next is Class.Numeric or Class.Prefix or Class.Postfix or Class.Alphabetic or Class.HebrewLetter or Class.Open,
            Class.Numeric => next is Class.Alphabetic or Class.HebrewLetter or Class.Postfix or Class.Prefix or Class.Numeric or Class.Open,
            Class.Prefix => IsIdeographic(next) || IsHangul(next) || IsOpen(next) || next is Class.EmojiBase or Class.EmojiModifier or Class.Alphabetic or Class.HebrewLetter or Class.Numeric,
            Class.Postfix => IsOpen(next) || next is Class.Alphabetic or Class.HebrewLetter or Class.Numeric,
            Class.Close => next is Class.Postfix or Class.Prefix,
            Class.CloseParenthesis => next is Class.Postfix or Class.Prefix or Class.Alphabetic or Class.HebrewLetter or Class.Numeric,
            Class.Hyphen or Class.Symbol => next == Class.Numeric,
            Class.InfixSeparator => next is Class.Numeric or Class.Alphabetic or Class.HebrewLetter,
            Class.Ideograph => next is Class.Postfix,
            Class.UnassignedPictograph or Class.EmojiBase => next is Class.Postfix or Class.EmojiModifier,
            Class.EmojiModifier => next == Class.Postfix,
            Class.LeadingJamo => next is Class.LeadingJamo or Class.VowelJamo or Class.HangulTwo or Class.HangulThree or Class.Postfix,
            Class.VowelJamo or Class.HangulTwo => next is Class.VowelJamo or Class.TrailingJamo or Class.Postfix,
            Class.TrailingJamo or Class.HangulThree => next is Class.TrailingJamo or Class.Postfix,
            Class.RegionalIndicator => next == Class.RegionalIndicator && indicators % 2 == 1,
            _ => false,
        });
    }

    /// <summary>Gets whether a class is opening punctuation of either width.</summary>
    /// <param name="value">The class.</param>
    /// <returns><see langword="true"/> for opening punctuation.</returns>
    private static bool IsOpen(Class value) => value is Class.Open or Class.WideOpen;

    /// <summary>Gets whether a class is an ideograph, an unassigned pictograph included.</summary>
    /// <param name="value">The class.</param>
    /// <returns><see langword="true"/> for an ideograph.</returns>
    private static bool IsIdeographic(Class value) => value is Class.Ideograph or Class.UnassignedPictograph;

    /// <summary>Gets whether a class is a Hangul jamo or syllable.</summary>
    /// <param name="value">The class.</param>
    /// <returns><see langword="true"/> for Hangul.</returns>
    private static bool IsHangul(Class value) => value is Class.LeadingJamo or Class.VowelJamo or Class.TrailingJamo or Class.HangulTwo or Class.HangulThree;
}
