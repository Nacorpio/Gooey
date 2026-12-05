using System.Text;
using Gooey;

/// <summary>
/// Tests the places the built-in line breaker allows a line to end, by the rules of UAX 14 for Unicode 15.0. A bar marks
/// each place a line may end, and an exclamation mark each place it must.
/// </summary>
public sealed class UnicodeLineBreakerTests
{
    /// <summary>Checks that a line may end after spaces, which stay on the line, and nowhere inside a word.</summary>
    [Test]
    public async Task A_line_may_end_after_spaces_but_not_inside_a_word()
    {
        await Assert.That(Mark("The quick  fox")).IsEqualTo("The |quick  |fox");
    }

    /// <summary>Checks that line feeds, carriage returns, the pair of both, and the Unicode line and paragraph separators end a line.</summary>
    [Test]
    public async Task Explicit_line_breaks_must_end_a_line()
    {
        await Assert.That(Mark("a\nb\r\nc\rd\u2028e\u2029f\u0085g\n\nh")).IsEqualTo("a\n!b\r\n!c\r!d\u2028!e\u2029!f\u0085!g\n!\n!h");
        await Assert.That(Mark("a \n b")).IsEqualTo("a \n! |b");
    }

    /// <summary>Checks that a line ending in a break character reports it as mandatory at the end of the text too.</summary>
    [Test]
    public async Task A_break_character_at_the_end_of_the_text_is_mandatory()
    {
        await Assert.That(Mark("a\n")).IsEqualTo("a\n!");
        await Assert.That(Mark("a")).IsEqualTo("a");
    }

    /// <summary>Checks that punctuation stays with its word: no line starts with a closing mark or ends with an opening one.</summary>
    [Test]
    [Arguments("Hi, you. Why? No! (yes) [no] {so}", "Hi, |you. |Why? |No! |(yes) |[no] |{so}")]
    [Arguments("( a ) b", "( a ) |b")]
    [Arguments("a / b", "a / |b")]
    [Arguments("\u00aba\u00bb b", "\u00aba\u00bb |b")]
    [Arguments("\" (a)", "\" (a)")]
    [Arguments("a (b)c", "a |(b)c")]
    public async Task Punctuation_stays_with_its_word(string text, string expected)
    {
        await Assert.That(Mark(text)).IsEqualTo(expected);
    }

    /// <summary>Checks that hyphens and dashes let a line end after them, and numbers with their signs, separators and units stay whole.</summary>
    [Test]
    [Arguments("well-known", "well-|known")]
    [Arguments("-5 degrees", "-5 |degrees")]
    [Arguments("$1,234.50 or 99% of 10\u00b0", "$1,234.50 |or |99% |of |10\u00b0")]
    [Arguments("a\u2014b", "a|\u2014|b")]
    [Arguments("\u2014\u2014", "\u2014\u2014")]
    [Arguments("http://example.com/a/b", "http://|example.com/|a/|b")]
    public async Task Hyphens_and_numbers_break_where_uax_14_allows(string text, string expected)
    {
        await Assert.That(Mark(text)).IsEqualTo(expected);
    }

    /// <summary>Checks that no line ends beside a non-breaking space, a word joiner or a non-breaking hyphen, and one may end at a zero width space.</summary>
    [Test]
    [Arguments("a\u00a0b c", "a\u00a0b |c")]
    [Arguments("a-\u2060b", "a-\u2060b")]
    [Arguments("a\u2011b", "a\u2011b")]
    [Arguments("ab\u200bcd", "ab\u200b|cd")]
    [Arguments("ab\u200b  cd", "ab\u200b  |cd")]
    public async Task Joining_characters_decide_where_lines_may_end(string text, string expected)
    {
        await Assert.That(Mark(text)).IsEqualTo(expected);
    }

    /// <summary>Checks that Chinese, Japanese and Korean text may break between characters, but not before closing punctuation or small kana, nor after opening punctuation.</summary>
    [Test]
    [Arguments("\u4e2d\u6587\u5b57", "\u4e2d|\u6587|\u5b57")]
    [Arguments("\u4e2d\u6587\u3002\u5b57", "\u4e2d|\u6587\u3002|\u5b57")]
    [Arguments("\u4e2d\u300c\u6587\u300d\u5b57", "\u4e2d|\u300c\u6587\u300d|\u5b57")]
    [Arguments("\u304d\u3083", "\u304d\u3083")]
    [Arguments("a\u300cb", "a|\u300cb")]
    [Arguments("\ud55c\uad6d \uc5b4", "\ud55c|\uad6d |\uc5b4")]
    [Arguments("\u1112\u1161\u11ab\u1100", "\u1112\u1161\u11ab|\u1100")]
    public async Task East_asian_text_breaks_between_characters(string text, string expected)
    {
        await Assert.That(Mark(text)).IsEqualTo(expected);
    }

    /// <summary>Checks that no line ends inside an emoji sequence, a flag, a skin tone or a letter with combining marks.</summary>
    [Test]
    [Arguments("\ud83d\ude00\ud83d\ude00", "\ud83d\ude00|\ud83d\ude00")]
    [Arguments("\ud83d\udc68\u200d\ud83d\udc69\u200d\ud83d\udc67", "\ud83d\udc68\u200d\ud83d\udc69\u200d\ud83d\udc67")]
    [Arguments("\ud83d\udc4d\ud83c\udffd!", "\ud83d\udc4d\ud83c\udffd!")]
    [Arguments("\ud83c\uddf8\ud83c\uddea\ud83c\uddf3\ud83c\uddf4", "\ud83c\uddf8\ud83c\uddea|\ud83c\uddf3\ud83c\uddf4")]
    [Arguments("e\u0301e\u0301 a", "e\u0301e\u0301 |a")]
    [Arguments("\u4e2d\u0301\u6587", "\u4e2d\u0301|\u6587")]
    public async Task No_line_ends_inside_a_sequence(string text, string expected)
    {
        await Assert.That(Mark(text)).IsEqualTo(expected);
    }

    /// <summary>Checks that a Hebrew letter and its hyphen stay with what follows.</summary>
    [Test]
    public async Task A_hebrew_hyphen_does_not_end_a_line()
    {
        await Assert.That(Mark("\u05d0-\u05d1 \u05d2")).IsEqualTo("\u05d0-\u05d1 |\u05d2");
    }

    /// <summary>Checks that asking again from any place the breaker reported gives the places a walk from the start gives.</summary>
    [Test]
    public async Task Places_found_from_a_reported_place_are_those_of_the_whole_text()
    {
        const string text = "A (quick) \"brown\" fox-hound\u00a0jumps $3.50 \u4e2d\u6587\u3002 \ud83c\uddf8\ud83c\uddea\ud83c\uddf3 ok\r\n\n end";
        var breaker = UnicodeLineBreaker.Default;

        List<int> ends = [];
        for (var i = 0; i < text.Length;)
        {
            i = breaker.FindNextBreak(text, i).Index;
            ends.Add(i);
        }

        for (var from = 0; from < ends.Count - 1; from++)
            await Assert.That(breaker.FindNextBreak(text.AsSpan(ends[from]), 0).Index + ends[from]).IsEqualTo(ends[from + 1]);
    }

    /// <summary>Checks that the places found before the last code point of an unchanged beginning stay, whatever is appended.</summary>
    [Test]
    public async Task Places_well_before_a_change_are_stable()
    {
        var breaker = UnicodeLineBreaker.Default;

        await Assert.That(breaker.GetStableLength("one two three", 8)).IsEqualTo(6);
        await Assert.That(breaker.GetStableLength("one", 1)).IsEqualTo(0);
        await Assert.That(breaker.GetStableLength("", 0)).IsEqualTo(0);
    }

    /// <summary>Checks that finding places allocates nothing.</summary>
    [Test]
    public async Task Finding_places_allocates_nothing()
    {
        const string text = "A (quick) brown fox-hound \u4e2d\u6587 \ud83d\ude00\n end";
        Walk(text);

        var before = GC.GetAllocatedBytesForCurrentThread();
        Walk(text);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(allocated).IsEqualTo(0);
    }

    /// <summary>Helper: finds every place of a text.</summary>
    /// <param name="text">The text.</param>
    private static void Walk(string text)
    {
        for (var i = 0; i < text.Length;)
            i = UnicodeLineBreaker.Default.FindNextBreak(text, i).Index;
    }

    /// <summary>Helper: writes a text with a bar at each place a line may end and an exclamation mark where it must.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The marked text.</returns>
    private static string Mark(string text)
    {
        var marked = new StringBuilder();
        for (var start = 0; start < text.Length;)
        {
            var next = UnicodeLineBreaker.Default.FindNextBreak(text, start);
            marked.Append(text, start, next.Index - start);
            if (next.IsMandatory)
                marked.Append('!');
            else if (next.Index < text.Length)
                marked.Append('|');

            start = next.Index;
        }

        return marked.ToString();
    }
}
