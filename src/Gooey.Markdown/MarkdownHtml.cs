using System.Collections.Frozen;

namespace Gooey.Markdown;

/// <summary>Recognizes the start and end of the seven kinds of HTML block that CommonMark defines.</summary>
internal static class MarkdownHtml
{
    /// <summary>The tag names that open an HTML block of type 6, compared without regard to case.</summary>
    private static readonly FrozenSet<string>.AlternateLookup<ReadOnlySpan<char>> _blockTags = FrozenSet
        .Create(
            StringComparer.OrdinalIgnoreCase,
            "address", "article", "aside", "base", "basefont", "blockquote", "body", "caption", "center", "col",
            "colgroup", "dd", "details", "dialog", "dir", "div", "dl", "dt", "fieldset", "figcaption", "figure",
            "footer", "form", "frame", "frameset", "h1", "h2", "h3", "h4", "h5", "h6", "head", "header", "hr",
            "html", "iframe", "legend", "li", "link", "main", "menu", "menuitem", "nav", "noframes", "ol",
            "optgroup", "option", "p", "param", "search", "section", "summary", "table", "tbody", "td", "tfoot",
            "th", "thead", "title", "tr", "track", "ul")
        .GetAlternateLookup<ReadOnlySpan<char>>();

    /// <summary>Finds which HTML block start condition a line meets.</summary>
    /// <param name="line">The text of the line, from its first non-space character.</param>
    /// <param name="canInterruptParagraph">Whether the block starts where a paragraph could be continued, which rules out type 7.</param>
    /// <returns>The type, 1 to 7, or 0 when the line does not start an HTML block.</returns>
    internal static int StartType(ReadOnlySpan<char> line, bool canInterruptParagraph)
    {
        if (line.Length < 2 || line[0] != '<')
            return 0;

        if (IsType1(line))
            return 1;
        if (line.StartsWith("<!--", StringComparison.Ordinal))
            return 2;
        if (line[1] == '?')
            return 3;
        if (line[1] == '!' && line.Length > 2 && char.IsAsciiLetter(line[2]))
            return 4;
        if (line.StartsWith("<![CDATA[", StringComparison.Ordinal))
            return 5;
        if (IsType6(line))
            return 6;

        return canInterruptParagraph && IsCompleteTag(line) ? 7 : 0;
    }

    /// <summary>Checks whether a line ends an HTML block of type 1 to 5.</summary>
    /// <param name="type">The type of the block, 1 to 5.</param>
    /// <param name="line">The text of the line.</param>
    /// <returns><see langword="true"/> when the line holds the end condition of the type.</returns>
    internal static bool EndsBlock(int type, ReadOnlySpan<char> line) => type switch
    {
        1 => line.Contains("</script>", StringComparison.OrdinalIgnoreCase)
            || line.Contains("</pre>", StringComparison.OrdinalIgnoreCase)
            || line.Contains("</style>", StringComparison.OrdinalIgnoreCase)
            || line.Contains("</textarea>", StringComparison.OrdinalIgnoreCase),
        2 => line.Contains("-->", StringComparison.Ordinal),
        3 => line.Contains("?>", StringComparison.Ordinal),
        4 => line.Contains('>'),
        5 => line.Contains("]]>", StringComparison.Ordinal),
        _ => false,
    };

    /// <summary>Checks for <c>&lt;script</c>, <c>&lt;pre</c>, <c>&lt;textarea</c> or <c>&lt;style</c>, followed by white space, <c>&gt;</c> or the end of the line.</summary>
    /// <param name="line">The text of the line, starting with <c>&lt;</c>.</param>
    /// <returns><see langword="true"/> when the line meets the condition.</returns>
    private static bool IsType1(ReadOnlySpan<char> line)
    {
        var name = line[1..];
        foreach (var candidate in (ReadOnlySpan<string>)["script", "pre", "textarea", "style"])
        {
            if (name.StartsWith(candidate, StringComparison.OrdinalIgnoreCase)
                && (name.Length == candidate.Length || IsWhitespace(name[candidate.Length]) || name[candidate.Length] == '>'))
                return true;
        }

        return false;
    }

    /// <summary>Checks for an opening or closing tag of a block-level element name.</summary>
    /// <param name="line">The text of the line, starting with <c>&lt;</c>.</param>
    /// <returns><see langword="true"/> when the tag name is on the list and is followed by white space, <c>&gt;</c>, <c>/&gt;</c> or the end of the line.</returns>
    private static bool IsType6(ReadOnlySpan<char> line)
    {
        var i = line[1] == '/' ? 2 : 1;
        var start = i;
        while (i < line.Length && (char.IsAsciiLetterOrDigit(line[i])))
            i++;

        if (i == start || !_blockTags.Contains(line[start..i]))
            return false;

        if (i == line.Length || IsWhitespace(line[i]) || line[i] == '>')
            return true;

        return line[i] == '/' && i + 1 < line.Length && line[i + 1] == '>';
    }

    /// <summary>Checks that a line holds one complete open or closing tag and nothing but white space after it.</summary>
    /// <param name="line">The text of the line, starting with <c>&lt;</c>.</param>
    /// <returns><see langword="true"/> when the line is a complete tag.</returns>
    private static bool IsCompleteTag(ReadOnlySpan<char> line)
    {
        var i = 1;
        var closing = line[1] == '/';
        if (closing)
            i++;

        if (i >= line.Length || !char.IsAsciiLetter(line[i]))
            return false;

        while (i < line.Length && (char.IsAsciiLetterOrDigit(line[i]) || line[i] == '-'))
            i++;

        if (closing)
        {
            SkipWhitespace(line, ref i);
            if (i >= line.Length || line[i] != '>')
                return false;

            return IsBlank(line[(i + 1)..]);
        }

        while (true)
        {
            var spaceStart = i;
            SkipWhitespace(line, ref i);
            if (i >= line.Length)
                return false;

            if (line[i] == '>')
                return IsBlank(line[(i + 1)..]);

            if (line[i] == '/')
                return i + 1 < line.Length && line[i + 1] == '>' && IsBlank(line[(i + 2)..]);

            if (i == spaceStart || !(char.IsAsciiLetter(line[i]) || line[i] == '_' || line[i] == ':'))
                return false;

            while (i < line.Length && (char.IsAsciiLetterOrDigit(line[i]) || line[i] is '_' or '.' or ':' or '-'))
                i++;

            var j = i;
            SkipWhitespace(line, ref j);
            if (j >= line.Length || line[j] != '=')
                continue;

            j++;
            SkipWhitespace(line, ref j);
            if (!SkipAttributeValue(line, ref j))
                return false;

            i = j;
        }
    }

    /// <summary>Skips an attribute value, quoted or not.</summary>
    /// <param name="line">The text of the line.</param>
    /// <param name="i">The position of the value, which moves past it.</param>
    /// <returns><see langword="true"/> when a well-formed value was skipped.</returns>
    private static bool SkipAttributeValue(ReadOnlySpan<char> line, ref int i)
    {
        if (i >= line.Length)
            return false;

        var c = line[i];
        if (c is '"' or '\'')
        {
            var close = line[(i + 1)..].IndexOf(c);
            if (close < 0)
                return false;

            i += close + 2;
            return true;
        }

        var start = i;
        while (i < line.Length && !IsWhitespace(line[i]) && line[i] is not ('"' or '\'' or '=' or '<' or '>' or '`'))
            i++;

        return i > start;
    }

    /// <summary>Moves a position past spaces, tabs and line breaks.</summary>
    /// <param name="line">The text of the line.</param>
    /// <param name="i">The position, which moves to the next character that is not white space.</param>
    private static void SkipWhitespace(ReadOnlySpan<char> line, ref int i)
    {
        while (i < line.Length && IsWhitespace(line[i]))
            i++;
    }

    /// <summary>Checks that text holds nothing but white space.</summary>
    /// <param name="text">The text to check.</param>
    /// <returns><see langword="true"/> when the text is empty or only white space.</returns>
    private static bool IsBlank(ReadOnlySpan<char> text) => text.IndexOfAnyExcept(" \t\n\r\f\v") < 0;

    /// <summary>Checks for a white space character in the sense of CommonMark.</summary>
    /// <param name="c">The character to check.</param>
    /// <returns><see langword="true"/> for a space, tab, line feed, form feed or carriage return.</returns>
    private static bool IsWhitespace(char c) => c is ' ' or '\t' or '\n' or '\f' or '\r';
}
