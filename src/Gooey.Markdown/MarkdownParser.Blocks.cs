using System.Text;

namespace Gooey.Markdown;

public sealed partial class MarkdownParser
{
    /// <summary>Parses the current line and starts the next one.</summary>
    private void IncorporateLine()
    {
        ParseLine();
        _lineLength = 0;
    }

    /// <summary>Adds the current line to the open blocks, closing the blocks that it ends and opening the blocks that it starts.</summary>
    private void ParseLine()
    {
        var line = Line;
        var container = _document;
        _oldTip = _tip;
        _offset = 0;
        _column = 0;
        _blank = false;
        _partiallyConsumedTab = false;
        _skipFirstLine = false;
        _lineNumber++;

        // Let each open block, outermost first, claim the start of the line.
        MarkdownBlock? lastChild;
        while ((lastChild = container.LastChild) is { IsOpen: true })
        {
            container = lastChild;
            FindNextNonspace();

            var result = Continue(container);
            if (result == 2)
                return;

            if (result == 1)
            {
                container = container.Parent!;
                break;
            }
        }

        _allClosed = container == _oldTip;
        _lastMatchedContainer = container;

        // Then look for blocks that the rest of the line starts.
        var matchedLeaf = container.Kind != MarkdownBlockKind.Paragraph && AcceptsLines(container.Kind);
        while (!matchedLeaf)
        {
            FindNextNonspace();

            if (!_indented && !IsMaybeSpecial(Peek(line, _nextNonspace)))
            {
                AdvanceNextNonspace();
                break;
            }

            var started = TryStartBlock(ref container);
            if (started == 0)
            {
                AdvanceNextNonspace();
                break;
            }

            matchedLeaf = started == 2;
        }

        // What is left of the line is text for the deepest block.
        if (!_allClosed && !_blank && _tip.Kind == MarkdownBlockKind.Paragraph)
        {
            AddLine();
            return;
        }

        CloseUnmatchedBlocks();

        if (_blank && container.LastChild is { } last)
            last.LastLineBlank = true;

        var kind = container.Kind;
        var lastLineBlank = _blank
            && !(kind == MarkdownBlockKind.BlockQuote
                || (kind == MarkdownBlockKind.CodeBlock && container.IsFenced)
                || (kind == MarkdownBlockKind.ListItem && container.ChildCount == 0 && container.StartLine == _lineNumber));

        for (var block = container; block is not null; block = block.Parent)
            block.LastLineBlank = lastLineBlank;

        if (AcceptsLines(kind))
        {
            if (_skipFirstLine)
                _skipFirstLine = false;
            else
                AddLine();

            if (kind == MarkdownBlockKind.HtmlBlock
                && container.HtmlBlockType is >= 1 and <= 5
                && MarkdownHtml.EndsBlock(container.HtmlBlockType, line[_offset..]))
                Finalize(container);
        }
        else if (_offset < line.Length && !_blank)
        {
            AddChild(MarkdownBlockKind.Paragraph);
            AdvanceNextNonspace();
            AddLine();
        }
    }

    /// <summary>Asks an open block whether the current line continues it.</summary>
    /// <param name="block">The open block.</param>
    /// <returns>0 when the line continues the block, 1 when it does not, and 2 when the line ended the block and is used up.</returns>
    private int Continue(MarkdownBlock block)
    {
        var line = Line;

        switch (block.Kind)
        {
            case MarkdownBlockKind.BlockQuote:
                if (_indented || Peek(line, _nextNonspace) != '>')
                    return 1;

                AdvanceNextNonspace();
                AdvanceOffset(1, false);
                if (IsSpaceOrTab(Peek(line, _offset)))
                    AdvanceOffset(1, true);

                return 0;

            case MarkdownBlockKind.ListItem:
                if (_blank)
                {
                    if (block.ChildCount == 0)
                        return 1;

                    AdvanceNextNonspace();
                }
                else if (_indent >= block.MarkerOffset + block.Padding)
                    AdvanceOffset(block.MarkerOffset + block.Padding, true);
                else
                    return 1;

                return 0;

            case MarkdownBlockKind.CodeBlock:
                return ContinueCode(block, line);

            case MarkdownBlockKind.HtmlBlock:
                return _blank && (block.HtmlBlockType == 6 || block.HtmlBlockType == 7) ? 1 : 0;

            case MarkdownBlockKind.Paragraph:
                return _blank ? 1 : 0;

            case MarkdownBlockKind.Heading:
            case MarkdownBlockKind.ThematicBreak:
                return 1;

            default:
                return 0;
        }
    }

    /// <summary>Asks an open code block whether the current line continues it.</summary>
    /// <param name="block">The open code block.</param>
    /// <param name="line">The current line.</param>
    /// <returns>0 when the line is code, 1 when it ends an indented block, and 2 when it is the closing fence.</returns>
    private int ContinueCode(MarkdownBlock block, ReadOnlySpan<char> line)
    {
        if (!block.IsFenced)
        {
            if (_indent >= CodeIndent)
                AdvanceOffset(CodeIndent, true);
            else if (_blank)
                AdvanceNextNonspace();
            else
                return 1;

            return 0;
        }

        if (_indent <= 3 && Peek(line, _nextNonspace) == block.FenceChar)
        {
            var fence = line[_nextNonspace..];
            var run = CountRun(fence, block.FenceChar);
            if (run >= block.FenceLength && IsSpacesOrTabs(fence[run..]))
            {
                Finalize(block);

                return 2;
            }
        }

        for (var skip = block.FenceOffset; skip > 0 && IsSpaceOrTab(Peek(line, _offset)); skip--)
            AdvanceOffset(1, true);

        return 0;
    }

    /// <summary>Tries each block start, in the order of CommonMark, on the rest of the current line.</summary>
    /// <param name="container">The deepest block that continued; set to the new block when one starts.</param>
    /// <returns>0 when no block starts, 1 when a container block starts, and 2 when a leaf block starts.</returns>
    private int TryStartBlock(ref MarkdownBlock container)
    {
        var line = Line;
        var rest = line[_nextNonspace..];

        if (!_indented && rest.Length > 0)
        {
            var first = rest[0];

            if (first == '>')
            {
                AdvanceNextNonspace();
                AdvanceOffset(1, false);
                if (IsSpaceOrTab(Peek(line, _offset)))
                    AdvanceOffset(1, true);

                CloseUnmatchedBlocks();
                AddChild(MarkdownBlockKind.BlockQuote);
                container = _tip;

                return 1;
            }

            if (first == '#' && TryStartAtxHeading(line, rest))
            {
                container = _tip;

                return 2;
            }

            if (first is '`' or '~' && TryStartFence(line, rest))
            {
                container = _tip;

                return 2;
            }

            if (first == '<')
            {
                var canInterrupt = container.Kind != MarkdownBlockKind.Paragraph
                    && !(!_allClosed && !_blank && _tip.Kind == MarkdownBlockKind.Paragraph);
                var type = MarkdownHtml.StartType(rest, canInterrupt);
                if (type != 0)
                {
                    CloseUnmatchedBlocks();
                    AddChild(MarkdownBlockKind.HtmlBlock).HtmlBlockType = type;
                    container = _tip;

                    return 2;
                }
            }

            if (first is '=' or '-' && container.Kind == MarkdownBlockKind.Paragraph && IsSetextUnderline(rest))
            {
                CloseUnmatchedBlocks();
                ResolveDefinitions(container);
                if (container.ContentLength > 0)
                {
                    container.Kind = MarkdownBlockKind.Heading;
                    container.Level = first == '=' ? 1 : 2;
                    AdvanceOffset(line.Length - _offset, false);
                    container = _tip;

                    return 2;
                }
            }

            if (first is '*' or '_' or '-' && IsThematicBreak(rest))
            {
                CloseUnmatchedBlocks();
                AddChild(MarkdownBlockKind.ThematicBreak);
                AdvanceOffset(line.Length - _offset, false);
                container = _tip;

                return 2;
            }
        }

        if ((!_indented || container.Kind == MarkdownBlockKind.List) && TryParseListMarker(line, container, out var ordered, out var start, out var marker, out var markerOffset, out var padding))
        {
            CloseUnmatchedBlocks();

            if (_tip.Kind != MarkdownBlockKind.List || _tip.IsOrdered != ordered || _tip.Marker != marker)
            {
                var list = AddChild(MarkdownBlockKind.List);
                list.IsOrdered = ordered;
                list.Start = start;
                list.Marker = marker;
            }

            var item = AddChild(MarkdownBlockKind.ListItem);
            item.Marker = marker;
            item.MarkerOffset = markerOffset;
            item.Padding = padding;
            container = _tip;

            return 1;
        }

        if (_indented && _tip.Kind != MarkdownBlockKind.Paragraph && !_blank)
        {
            AdvanceOffset(CodeIndent, true);
            CloseUnmatchedBlocks();
            AddChild(MarkdownBlockKind.CodeBlock);
            container = _tip;

            return 2;
        }

        return 0;
    }

    /// <summary>Starts an ATX heading when the rest of the line is one.</summary>
    /// <param name="line">The current line.</param>
    /// <param name="rest">The line from its first non-space character, which is <c>#</c>.</param>
    /// <returns><see langword="true"/> when a heading was opened and the line is used up.</returns>
    private bool TryStartAtxHeading(ReadOnlySpan<char> line, ReadOnlySpan<char> rest)
    {
        var hashes = CountRun(rest, '#');
        if (hashes > 6 || (hashes < rest.Length && !IsSpaceOrTab(rest[hashes])))
            return false;

        var markerLength = hashes;
        while (markerLength < rest.Length && IsSpaceOrTab(rest[markerLength]))
            markerLength++;

        AdvanceNextNonspace();
        AdvanceOffset(markerLength, false);
        CloseUnmatchedBlocks();

        var heading = AddChild(MarkdownBlockKind.Heading);
        heading.Level = hashes;
        heading.AppendContent(AtxContent(line[_offset..]));
        AdvanceOffset(line.Length - _offset, false);

        return true;
    }

    /// <summary>Starts a fenced code block when the rest of the line is an opening fence.</summary>
    /// <param name="line">The current line.</param>
    /// <param name="rest">The line from its first non-space character, which is a backtick or a tilde.</param>
    /// <returns><see langword="true"/> when a code block was opened and the line is used up.</returns>
    private bool TryStartFence(ReadOnlySpan<char> line, ReadOnlySpan<char> rest)
    {
        var fenceChar = rest[0];
        var length = CountRun(rest, fenceChar);
        if (length < 3 || (fenceChar == '`' && rest[length..].Contains('`')))
            return false;

        CloseUnmatchedBlocks();

        var block = AddChild(MarkdownBlockKind.CodeBlock);
        block.IsFenced = true;
        block.FenceChar = fenceChar;
        block.FenceLength = length;
        block.FenceOffset = _indent;

        AdvanceNextNonspace();
        AdvanceOffset(length, false);
        block.Info = UnescapeInfo(line[_offset..].Trim(" \t"));
        AdvanceOffset(line.Length - _offset, false);
        _skipFirstLine = true;

        return true;
    }

    /// <summary>Reads a list marker at the next non-space character and, when there is one, moves past it and the spaces after it.</summary>
    /// <param name="line">The current line.</param>
    /// <param name="container">The deepest block that continued.</param>
    /// <param name="ordered">Whether the marker is a number.</param>
    /// <param name="start">The number of an ordered marker.</param>
    /// <param name="marker">The bullet character, or the <c>.</c> or <c>)</c> that follows a number.</param>
    /// <param name="markerOffset">The indentation of the marker.</param>
    /// <param name="padding">The number of columns that the content of the item is indented by, from the marker.</param>
    /// <returns><see langword="true"/> when a list item starts here.</returns>
    private bool TryParseListMarker(ReadOnlySpan<char> line, MarkdownBlock container, out bool ordered, out int start, out char marker, out int markerOffset, out int padding)
    {
        ordered = false;
        start = 0;
        marker = '\0';
        markerOffset = _indent;
        padding = 0;

        var rest = line[_nextNonspace..];
        if (_indent >= CodeIndent || rest.Length == 0)
            return false;

        int markerLength;
        if (rest[0] is '*' or '+' or '-')
        {
            marker = rest[0];
            markerLength = 1;
        }
        else if (char.IsAsciiDigit(rest[0]))
        {
            var digits = 0;
            while (digits < rest.Length && char.IsAsciiDigit(rest[digits]))
                digits++;

            if (digits > 9 || digits >= rest.Length || rest[digits] is not ('.' or ')'))
                return false;

            start = int.Parse(rest[..digits], System.Globalization.CultureInfo.InvariantCulture);
            if (container.Kind == MarkdownBlockKind.Paragraph && start != 1)
                return false;

            ordered = true;
            marker = rest[digits];
            markerLength = digits + 1;
        }
        else
            return false;

        var next = Peek(line, _nextNonspace + markerLength);
        if (next != '\0' && next != ' ' && next != '\t')
            return false;

        if (container.Kind == MarkdownBlockKind.Paragraph && rest[markerLength..].IndexOfAnyExcept(" \t\f\v\r\n") < 0)
            return false;

        AdvanceNextNonspace();
        AdvanceOffset(markerLength, true);

        var spacesStartColumn = _column;
        var spacesStartOffset = _offset;
        do
        {
            AdvanceOffset(1, true);
            next = Peek(line, _offset);
        }
        while (_column - spacesStartColumn < 5 && IsSpaceOrTab(next));

        var blankItem = Peek(line, _offset) == '\0';
        var spacesAfterMarker = _column - spacesStartColumn;
        if (spacesAfterMarker >= 5 || spacesAfterMarker < 1 || blankItem)
        {
            padding = markerLength + 1;
            _column = spacesStartColumn;
            _offset = spacesStartOffset;
            if (IsSpaceOrTab(Peek(line, _offset)))
                AdvanceOffset(1, true);
        }
        else
            padding = markerLength + spacesAfterMarker;

        return true;
    }

    /// <summary>Closes the open blocks that the current line did not continue.</summary>
    private void CloseUnmatchedBlocks()
    {
        if (_allClosed)
            return;

        while (_oldTip != _lastMatchedContainer)
        {
            var parent = _oldTip.Parent!;
            Finalize(_oldTip);
            _oldTip = parent;
        }

        _allClosed = true;
    }

    /// <summary>Opens a block inside the deepest open block that can hold it, closing the blocks that cannot.</summary>
    /// <param name="kind">The kind of the new block.</param>
    /// <returns>The new block, which is now the deepest open block.</returns>
    private MarkdownBlock AddChild(MarkdownBlockKind kind)
    {
        while (!CanContain(_tip.Kind, kind))
            Finalize(_tip);

        var block = new MarkdownBlock(kind, _tip, _lineNumber);
        _tip.AddChild(block);
        _tip = block;

        return block;
    }

    /// <summary>Adds the rest of the current line, and a line feed, to the content of the deepest open block.</summary>
    private void AddLine()
    {
        var line = Line;

        if (_partiallyConsumedTab)
        {
            _offset++;
            var spaces = 4 - (_column % 4);
            for (var i = 0; i < spaces; i++)
                _tip.AppendContent(' ');
        }

        _tip.AppendContent(line[_offset..]);
        _tip.AppendContent('\n');
    }

    /// <summary>Closes a block, which then never changes again, and makes its parent the deepest open block.</summary>
    /// <param name="block">The block to close.</param>
    private void Finalize(MarkdownBlock block)
    {
        block.IsOpen = false;

        switch (block.Kind)
        {
            case MarkdownBlockKind.Paragraph:
                ResolveDefinitions(block);
                if (block.ContentLength == 0)
                {
                    block.Parent!.RemoveLastChild();
                    break;
                }

                TrimContentEnd(block);
                block.SealContent();
                break;

            case MarkdownBlockKind.Heading:
                TrimContentEnd(block);
                block.SealContent();
                break;

            case MarkdownBlockKind.CodeBlock:
                if (!block.IsFenced)
                    block.SetContentLength(TrailingBlankLinesStart(block.MutableContent) + 1);

                block.SealContent();
                break;

            case MarkdownBlockKind.HtmlBlock:
                block.SetContentLength(TrailingBlankLinesStart(block.MutableContent));
                block.SealContent();
                break;

            case MarkdownBlockKind.List:
                block.IsTight = ComputeTight(block);
                break;
        }

        _tip = block.Parent ?? block;
    }

    /// <summary>Removes trailing spaces, tabs and line feeds from the content of a block.</summary>
    /// <param name="block">The block to trim.</param>
    private static void TrimContentEnd(MarkdownBlock block)
    {
        var content = block.MutableContent;
        var length = content.Length;
        while (length > 0 && content[length - 1] is ' ' or '\t' or '\n')
            length--;

        block.SetContentLength(length);
    }

    /// <summary>Finds where the trailing blank lines of code or HTML start.</summary>
    /// <param name="content">The content of the block, whose lines each end in a line feed.</param>
    /// <returns>The index of the line feed that ends the last line that is not blank, or the length of the content when there are no blank lines.</returns>
    private static int TrailingBlankLinesStart(ReadOnlySpan<char> content)
    {
        var end = content.Length;
        while (end > 0)
        {
            var spaces = end;
            while (spaces > 0 && content[spaces - 1] == ' ')
                spaces--;

            if (spaces > 0 && content[spaces - 1] == '\n')
                end = spaces - 1;
            else
                break;
        }

        return end;
    }

    /// <summary>Decides whether a list is tight: no blank line separates its items, or the blocks of its items.</summary>
    /// <param name="list">The list that has just been closed.</param>
    /// <returns><see langword="true"/> when the list is tight.</returns>
    private static bool ComputeTight(MarkdownBlock list)
    {
        var items = list.Children;
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var hasNextItem = i + 1 < items.Count;
            if (hasNextItem && EndsWithBlankLine(item))
                return false;

            var blocks = item.Children;
            for (var j = 0; j < blocks.Count; j++)
            {
                if ((hasNextItem || j + 1 < blocks.Count) && EndsWithBlankLine(blocks[j]))
                    return false;
            }
        }

        return true;
    }

    /// <summary>Checks whether a block, or the last descendant that it ends with, ends with a blank line.</summary>
    /// <param name="block">The block to check.</param>
    /// <returns><see langword="true"/> when the block ends with a blank line.</returns>
    private static bool EndsWithBlankLine(MarkdownBlock? block)
    {
        while (block is not null)
        {
            if (block.LastLineBlank)
                return true;

            if (!block.LastLineChecked && block.Kind is MarkdownBlockKind.List or MarkdownBlockKind.ListItem)
            {
                block.LastLineChecked = true;
                block = block.LastChild;
            }
            else
            {
                block.LastLineChecked = true;
                break;
            }
        }

        return false;
    }

    /// <summary>Checks whether a kind of block can hold another kind.</summary>
    /// <param name="parent">The kind of the container.</param>
    /// <param name="child">The kind of the block to add.</param>
    /// <returns><see langword="true"/> when the container can hold the block.</returns>
    private static bool CanContain(MarkdownBlockKind parent, MarkdownBlockKind child) => parent switch
    {
        MarkdownBlockKind.Document or MarkdownBlockKind.BlockQuote or MarkdownBlockKind.ListItem => child != MarkdownBlockKind.ListItem,
        MarkdownBlockKind.List => child == MarkdownBlockKind.ListItem,
        _ => false,
    };

    /// <summary>Checks whether a kind of block collects the lines it is given as content.</summary>
    /// <param name="kind">The kind of the block.</param>
    /// <returns><see langword="true"/> for paragraphs, code blocks and HTML blocks.</returns>
    private static bool AcceptsLines(MarkdownBlockKind kind) => kind is MarkdownBlockKind.Paragraph or MarkdownBlockKind.CodeBlock or MarkdownBlockKind.HtmlBlock;

    /// <summary>Checks whether a character can begin any block start, so that other lines skip the block-start checks.</summary>
    /// <param name="c">The first character that is not a space or tab.</param>
    /// <returns><see langword="true"/> when a block start is possible.</returns>
    private static bool IsMaybeSpecial(char c) => c is '#' or '`' or '~' or '*' or '+' or '_' or '=' or '<' or '>' or '-' || char.IsAsciiDigit(c);

    /// <summary>Finds the next character that is not a space or tab, and what the line looks like from there.</summary>
    private void FindNextNonspace()
    {
        var line = Line;
        var i = _offset;
        var columns = _column;
        while (i < line.Length)
        {
            var c = line[i];
            if (c == ' ')
            {
                i++;
                columns++;
            }
            else if (c == '\t')
            {
                i++;
                columns += 4 - (columns % 4);
            }
            else
                break;
        }

        _blank = i >= line.Length;
        _nextNonspace = i;
        _nextNonspaceColumn = columns;
        _indent = columns - _column;
        _indented = _indent >= CodeIndent;
    }

    /// <summary>Moves to the next character that is not a space or tab.</summary>
    private void AdvanceNextNonspace()
    {
        _offset = _nextNonspace;
        _column = _nextNonspaceColumn;
        _partiallyConsumedTab = false;
    }

    /// <summary>Moves forward in the current line.</summary>
    /// <param name="count">The number of characters, or of columns when <paramref name="columns"/> is <see langword="true"/>, to move.</param>
    /// <param name="columns">Whether <paramref name="count"/> is in columns, so that a tab can be used in part.</param>
    private void AdvanceOffset(int count, bool columns)
    {
        var line = Line;
        while (count > 0 && _offset < line.Length)
        {
            if (line[_offset] == '\t')
            {
                var toTab = 4 - (_column % 4);
                if (columns)
                {
                    _partiallyConsumedTab = toTab > count;
                    var advance = _partiallyConsumedTab ? count : toTab;
                    _column += advance;
                    _offset += _partiallyConsumedTab ? 0 : 1;
                    count -= advance;
                }
                else
                {
                    _partiallyConsumedTab = false;
                    _column += toTab;
                    _offset++;
                    count--;
                }
            }
            else
            {
                _partiallyConsumedTab = false;
                _offset++;
                _column++;
                count--;
            }
        }
    }

    /// <summary>Reads a character of a line.</summary>
    /// <param name="line">The line.</param>
    /// <param name="index">The index of the character.</param>
    /// <returns>The character, or <c>\0</c> past the end of the line, where it cannot otherwise occur.</returns>
    private static char Peek(ReadOnlySpan<char> line, int index) => (uint)index < (uint)line.Length ? line[index] : '\0';

    /// <summary>Checks for a space or a tab.</summary>
    /// <param name="c">The character to check.</param>
    /// <returns><see langword="true"/> for a space or a tab.</returns>
    private static bool IsSpaceOrTab(char c) => c is ' ' or '\t';

    /// <summary>Checks that text holds nothing but spaces and tabs.</summary>
    /// <param name="text">The text to check.</param>
    /// <returns><see langword="true"/> when the text is empty or only spaces and tabs.</returns>
    private static bool IsSpacesOrTabs(ReadOnlySpan<char> text) => text.IndexOfAnyExcept(' ', '\t') < 0;

    /// <summary>Counts how many times a character repeats at the start of text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="c">The character.</param>
    /// <returns>The length of the run, which is 0 when the text does not start with the character.</returns>
    private static int CountRun(ReadOnlySpan<char> text, char c)
    {
        var count = 0;
        while (count < text.Length && text[count] == c)
            count++;

        return count;
    }

    /// <summary>Checks for a setext heading underline: a run of <c>=</c> or of <c>-</c>, then only spaces and tabs.</summary>
    /// <param name="rest">The line from its first non-space character.</param>
    /// <returns><see langword="true"/> when the line is an underline.</returns>
    private static bool IsSetextUnderline(ReadOnlySpan<char> rest) => IsSpacesOrTabs(rest[CountRun(rest, rest[0])..]);

    /// <summary>Checks for a thematic break: three or more of <c>*</c>, <c>-</c> or <c>_</c>, with only spaces and tabs between them.</summary>
    /// <param name="rest">The line from its first non-space character.</param>
    /// <returns><see langword="true"/> when the line is a thematic break.</returns>
    private static bool IsThematicBreak(ReadOnlySpan<char> rest)
    {
        var marker = rest[0];
        var count = 0;
        foreach (var c in rest)
        {
            if (c == marker)
                count++;
            else if (!IsSpaceOrTab(c))
                return false;
        }

        return count >= 3;
    }

    /// <summary>Takes the text of an ATX heading from what follows its marker: without the closing sequence and the spaces around it.</summary>
    /// <param name="text">The rest of the line after the opening marker and its spaces.</param>
    /// <returns>The heading text.</returns>
    private static ReadOnlySpan<char> AtxContent(ReadOnlySpan<char> text)
    {
        var trimmed = text.TrimEnd(" \t");
        if (trimmed.TrimStart(" \t") is { Length: > 0 } onlyHashes && onlyHashes.IndexOfAnyExcept('#') < 0)
            return default;

        var hashStart = trimmed.Length;
        while (hashStart > 0 && trimmed[hashStart - 1] == '#')
            hashStart--;

        if (hashStart < trimmed.Length && hashStart > 0 && IsSpaceOrTab(trimmed[hashStart - 1]))
            return trimmed[..hashStart].TrimEnd(" \t");

        return trimmed;
    }

    /// <summary>Makes an info string from the text after an opening fence, resolving backslash escapes.</summary>
    /// <param name="text">The trimmed text after the fence.</param>
    /// <returns>The info string.</returns>
    private static string UnescapeInfo(ReadOnlySpan<char> text)
    {
        if (!text.Contains('\\'))
            return text.Length == 0 ? string.Empty : new string(text);

        var builder = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '\\' && i + 1 < text.Length && IsEscapable(text[i + 1]))
                i++;

            builder.Append(text[i]);
        }

        return builder.ToString();
    }
}
