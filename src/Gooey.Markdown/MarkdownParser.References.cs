using System.Text;

namespace Gooey.Markdown;

public sealed partial class MarkdownParser
{
    /// <summary>Removes the link reference definitions from the start of a paragraph and collects them.</summary>
    /// <param name="paragraph">The paragraph whose content may start with definitions.</param>
    private void ResolveDefinitions(MarkdownBlock paragraph)
    {
        while (paragraph.ContentLength > 0 && paragraph.Content[0] == '[')
        {
            var consumed = ParseReference(paragraph.Content);
            if (consumed == 0)
                break;

            paragraph.RemoveContentStart(consumed);
        }
    }

    /// <summary>Reads one link reference definition from the start of text, and records it unless its label is already defined.</summary>
    /// <param name="text">The content of a paragraph.</param>
    /// <returns>The number of characters that the definition takes, including its line ending, or 0 when the text does not start with a definition.</returns>
    private int ParseReference(ReadOnlySpan<char> text)
    {
        var pos = 0;
        if (!ParseLinkLabel(text, ref pos))
            return 0;

        var label = text[1..(pos - 1)];
        if (pos >= text.Length || text[pos] != ':')
            return 0;

        pos++;
        SkipSpacesAndNewline(text, ref pos);

        if (!ParseLinkDestination(text, ref pos, out var destination))
            return 0;

        var beforeTitle = pos;
        SkipSpacesAndNewline(text, ref pos);

        var title = default(ReadOnlySpan<char>);
        var hasTitle = pos != beforeTitle && ParseLinkTitle(text, ref pos, out title);
        if (!hasTitle)
            pos = beforeTitle;

        var end = MatchLineEnd(text, pos);
        if (end < 0)
        {
            if (!hasTitle)
                return 0;

            hasTitle = false;
            end = MatchLineEnd(text, beforeTitle);
            if (end < 0)
                return 0;
        }

        var normalized = NormalizeLabel(label);
        if (normalized.Length == 0)
            return 0;

        if (!_definitions.ContainsKey(normalized))
            _definitions[normalized] = new(new string(destination), hasTitle ? new string(title) : null);

        return end;
    }

    /// <summary>Reads a link label: text in square brackets with no unescaped brackets inside and at most 999 characters.</summary>
    /// <param name="text">The text, which must start with the label.</param>
    /// <param name="pos">Receives the position after the closing bracket.</param>
    /// <returns><see langword="true"/> when the text starts with a link label.</returns>
    private static bool ParseLinkLabel(ReadOnlySpan<char> text, ref int pos)
    {
        if (text.Length == 0 || text[0] != '[')
            return false;

        var i = 1;
        while (i < text.Length)
        {
            var c = text[i];
            if (c == '\\' && i + 1 < text.Length)
                i += 2;
            else if (c == '[')
                return false;
            else if (c == ']')
            {
                pos = i + 1;

                return i - 1 <= 999;
            }
            else
                i++;
        }

        return false;
    }

    /// <summary>Reads a link destination: either in angle brackets, or without spaces and with balanced parentheses.</summary>
    /// <param name="text">The text.</param>
    /// <param name="pos">The position of the destination, which moves past it.</param>
    /// <param name="destination">Receives the destination as written, without angle brackets.</param>
    /// <returns><see langword="true"/> when a destination was read.</returns>
    private static bool ParseLinkDestination(ReadOnlySpan<char> text, scoped ref int pos, out ReadOnlySpan<char> destination)
    {
        destination = default;
        if (pos < text.Length && text[pos] == '<')
        {
            var i = pos + 1;
            while (i < text.Length)
            {
                var c = text[i];
                if (c == '>')
                {
                    destination = text[(pos + 1)..i];
                    pos = i + 1;

                    return true;
                }

                if (c is '<' or '\n' or '\0')
                    return false;

                i += c == '\\' && i + 1 < text.Length ? 2 : 1;
            }

            return false;
        }

        var start = pos;
        var depth = 0;
        var j = pos;
        while (j < text.Length)
        {
            var c = text[j];
            if (c == '\\' && j + 1 < text.Length && IsEscapable(text[j + 1]))
                j += 2;
            else if (c == '(')
            {
                depth++;
                j++;
            }
            else if (c == ')')
            {
                if (depth < 1)
                    break;

                depth--;
                j++;
            }
            else if (c <= ' ')
                break;
            else
                j++;
        }

        var empty = j == start;
        var stoppedAtParen = j < text.Length && text[j] == ')';
        if ((empty && !stoppedAtParen) || depth != 0)
            return false;

        destination = text[start..j];
        pos = j;

        return true;
    }

    /// <summary>Reads a link title in double quotes, single quotes or parentheses.</summary>
    /// <param name="text">The text.</param>
    /// <param name="pos">The position of the title, which moves past it.</param>
    /// <param name="title">Receives the title as written, without its quotes.</param>
    /// <returns><see langword="true"/> when a title was read.</returns>
    private static bool ParseLinkTitle(ReadOnlySpan<char> text, scoped ref int pos, out ReadOnlySpan<char> title)
    {
        title = default;
        if (pos >= text.Length)
            return false;

        var open = text[pos];
        var close = open switch
        {
            '"' => '"',
            '\'' => '\'',
            '(' => ')',
            _ => '\0',
        };

        if (close == '\0')
            return false;

        var i = pos + 1;
        while (i < text.Length)
        {
            var c = text[i];
            if (c == '\\' && i + 1 < text.Length)
                i += 2;
            else if (c == close)
            {
                title = text[(pos + 1)..i];
                pos = i + 1;

                return true;
            }
            else if (c == '\0' || (open == '(' && c == '('))
                return false;
            else
                i++;
        }

        return false;
    }

    /// <summary>Moves a position past spaces and tabs, at most one line ending, and the spaces and tabs after it.</summary>
    /// <param name="text">The text.</param>
    /// <param name="pos">The position, which moves forward.</param>
    private static void SkipSpacesAndNewline(ReadOnlySpan<char> text, ref int pos)
    {
        while (pos < text.Length && IsSpaceOrTab(text[pos]))
            pos++;

        if (pos < text.Length && text[pos] == '\n')
        {
            pos++;
            while (pos < text.Length && IsSpaceOrTab(text[pos]))
                pos++;
        }
    }

    /// <summary>Checks that only spaces and tabs remain on the line, and finds where the next line starts.</summary>
    /// <param name="text">The text.</param>
    /// <param name="pos">The position to check from.</param>
    /// <returns>The position after the line ending, or the length of the text, or -1 when something else remains on the line.</returns>
    private static int MatchLineEnd(ReadOnlySpan<char> text, int pos)
    {
        while (pos < text.Length && IsSpaceOrTab(text[pos]))
            pos++;

        if (pos == text.Length)
            return pos;

        return text[pos] == '\n' ? pos + 1 : -1;
    }

    /// <summary>Makes the key of a link label: trimmed, lowercased and with each run of white space collapsed to one space.</summary>
    /// <param name="label">The label, without brackets.</param>
    /// <returns>The normalized label, which is empty when the label holds only white space.</returns>
    private static string NormalizeLabel(ReadOnlySpan<char> label)
    {
        var builder = new StringBuilder(label.Length);
        var pendingSpace = false;
        foreach (var c in label)
        {
            if (c is ' ' or '\t' or '\n' or '\r' or '\f' or '\v')
            {
                pendingSpace = builder.Length > 0;
                continue;
            }

            if (pendingSpace)
                builder.Append(' ');

            pendingSpace = false;
            builder.Append(char.ToLowerInvariant(char.ToUpperInvariant(c)));
        }

        return builder.ToString();
    }

    /// <summary>Checks for an ASCII punctuation character, which a backslash can escape.</summary>
    /// <param name="c">The character to check.</param>
    /// <returns><see langword="true"/> for ASCII punctuation.</returns>
    private static bool IsEscapable(char c) => c is >= '!' and <= '/' or >= ':' and <= '@' or >= '[' and <= '`' or >= '{' and <= '~';
}
