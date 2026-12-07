namespace Gooey.Markdown;

/// <summary>Parses the blocks of a Markdown document as its text streams in, and re-parses only what is still open.</summary>
/// <remarks>
/// <para>The parser follows CommonMark 0.31 for block structure. It reads one line at a time and keeps the stack of open blocks between calls to <see cref="Append(ReadOnlySpan{char})"/>, so a new token reaches only the open blocks at the end of the document. Every block that a line closes is final: it keeps its identity and never changes again.</para>
/// <para>A line is parsed when its line ending arrives, or when <see cref="Complete"/> is called for the last line. The text of a line that has not ended yet is in <see cref="PendingText"/>, which a view shows after the open leaf block. Appending text to a block that is open and has room in its buffer allocates nothing.</para>
/// <para>Link reference definitions are removed from the blocks and collected in <see cref="Definitions"/>. A definition is known once its paragraph is closed. Inline syntax is not parsed here: a leaf block holds its raw source in <see cref="MarkdownBlock.Text"/>.</para>
/// <para>A parser is used from one thread at a time.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var parser = new MarkdownParser();
///
/// parser.Append("# Title\n\nFirst para");
/// parser.Append("graph\n\n- one\n- two\n");
/// parser.Complete();
///
/// foreach (var block in parser.Blocks)
///     Console.WriteLine($"{block.Kind} (closed: {block.IsClosed})");
/// </code>
/// </example>
public sealed partial class MarkdownParser
{
    /// <summary>The number of columns of indentation that makes a line an indented code line.</summary>
    private const int CodeIndent = 4;

    /// <summary>The link reference definitions found so far, by normalized label.</summary>
    private readonly Dictionary<string, MarkdownLinkDefinition> _definitions = [];

    /// <summary>The characters of the line that is being read.</summary>
    private char[] _line = new char[256];

    /// <summary>The number of used characters in <see cref="_line"/>.</summary>
    private int _lineLength;

    /// <summary>Whether the last character read was a carriage return, so that a following line feed belongs to it.</summary>
    private bool _lastWasCr;

    /// <summary>Whether <see cref="Complete"/> has been called.</summary>
    private bool _completed;

    /// <summary>The root block.</summary>
    private MarkdownBlock _document;

    /// <summary>The deepest open block.</summary>
    private MarkdownBlock _tip;

    /// <summary>The deepest open block as it was before the current line.</summary>
    private MarkdownBlock _oldTip;

    /// <summary>The deepest open block whose continuation the current line matched.</summary>
    private MarkdownBlock _lastMatchedContainer;

    /// <summary>Whether the current line has closed every block that it did not continue.</summary>
    private bool _allClosed;

    /// <summary>The 1-based number of the current line.</summary>
    private int _lineNumber;

    /// <summary>The index of the next unread character of the current line.</summary>
    private int _offset;

    /// <summary>The column of <see cref="_offset"/>, with tabs expanded to multiples of four.</summary>
    private int _column;

    /// <summary>The index of the next character that is not a space or tab.</summary>
    private int _nextNonspace;

    /// <summary>The column of <see cref="_nextNonspace"/>.</summary>
    private int _nextNonspaceColumn;

    /// <summary>The number of columns between <see cref="_column"/> and <see cref="_nextNonspaceColumn"/>.</summary>
    private int _indent;

    /// <summary>Whether <see cref="_indent"/> is enough for an indented code line.</summary>
    private bool _indented;

    /// <summary>Whether the rest of the current line is blank.</summary>
    private bool _blank;

    /// <summary>Whether a tab at <see cref="_offset"/> has been used in part.</summary>
    private bool _partiallyConsumedTab;

    /// <summary>Whether the current line opened a fenced code block, whose info string is not content.</summary>
    private bool _skipFirstLine;

    /// <summary>Creates a parser with an empty document.</summary>
    public MarkdownParser()
    {
        _document = new(MarkdownBlockKind.Document, null, 0);
        _tip = _document;
        _oldTip = _document;
        _lastMatchedContainer = _document;
    }

    /// <summary>Gets the document, the root block of everything that has been parsed.</summary>
    public MarkdownBlock Document => _document;

    /// <summary>Gets the top-level blocks of the document, in order. The last one may still be open.</summary>
    public IReadOnlyList<MarkdownBlock> Blocks => _document.Children;

    /// <summary>Gets the link reference definitions found so far, by label. Labels are normalized: trimmed, lowercased and with each run of white space collapsed to one space.</summary>
    public IReadOnlyDictionary<string, MarkdownLinkDefinition> Definitions => _definitions;

    /// <summary>Gets the text of the line that has not ended yet. It is not part of any block until its line ending, or <see cref="Complete"/>, arrives.</summary>
    public ReadOnlySpan<char> PendingText => _line.AsSpan(0, _lineLength);

    /// <summary>Gets whether <see cref="Complete"/> has been called, so that every block is closed.</summary>
    public bool IsComplete => _completed;

    /// <summary>Gets the current line.</summary>
    private ReadOnlySpan<char> Line => _line.AsSpan(0, _lineLength);

    /// <summary>Parses a whole document in one piece.</summary>
    /// <param name="markdown">The Markdown text.</param>
    /// <returns>A completed parser that holds the blocks of the text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="markdown"/> is <see langword="null"/>.</exception>
    public static MarkdownParser Parse(string markdown)
    {
        ArgumentNullException.ThrowIfNull(markdown);

        var parser = new MarkdownParser();
        parser.Append(markdown);
        parser.Complete();

        return parser;
    }

    /// <summary>Appends text to the document, and parses every line that the text ends.</summary>
    /// <param name="text">The next piece of the document. It may end anywhere, even in the middle of a line ending.</param>
    /// <exception cref="InvalidOperationException">The parser is complete. Call <see cref="Reset"/> first.</exception>
    public void Append(ReadOnlySpan<char> text)
    {
        if (_completed)
            throw new InvalidOperationException("The parser is complete. Call Reset to parse another document.");

        foreach (var c in text)
        {
            if (_lastWasCr)
            {
                _lastWasCr = false;
                if (c == '\n')
                    continue;
            }

            switch (c)
            {
                case '\n':
                    IncorporateLine();
                    break;
                case '\r':
                    IncorporateLine();
                    _lastWasCr = true;
                    break;
                default:
                    PushLineChar(c == '\0' ? '�' : c);
                    break;
            }
        }
    }

    /// <summary>Appends text to the document, and parses every line that the text ends.</summary>
    /// <param name="text">The next piece of the document.</param>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The parser is complete. Call <see cref="Reset"/> first.</exception>
    public void Append(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        Append(text.AsSpan());
    }

    /// <summary>Ends the document: parses the last line if it has no line ending, and closes every open block.</summary>
    /// <remarks>Calling it again does nothing.</remarks>
    public void Complete()
    {
        if (_completed)
            return;

        if (_lineLength > 0)
            IncorporateLine();

        while (_tip.IsOpen)
            Finalize(_tip);

        _completed = true;
    }

    /// <summary>Clears the parser, so it holds an empty document again. Blocks that it produced before stay as they are.</summary>
    public void Reset()
    {
        _document = new(MarkdownBlockKind.Document, null, 0);
        _tip = _document;
        _oldTip = _document;
        _lastMatchedContainer = _document;
        _definitions.Clear();
        _lineLength = 0;
        _lineNumber = 0;
        _lastWasCr = false;
        _completed = false;
    }

    /// <summary>Looks up a link reference definition by the label as it is written in a link.</summary>
    /// <param name="label">The label, without brackets. Case and runs of white space do not matter.</param>
    /// <param name="definition">The definition, or the default value when there is none.</param>
    /// <returns><see langword="true"/> when a definition with that label exists.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="label"/> is <see langword="null"/>.</exception>
    public bool TryGetDefinition(string label, out MarkdownLinkDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(label);

        return _definitions.TryGetValue(NormalizeLabel(label), out definition);
    }

    /// <summary>Adds a character to the current line.</summary>
    /// <param name="c">The character to add.</param>
    private void PushLineChar(char c)
    {
        if (_lineLength == _line.Length)
            Array.Resize(ref _line, _line.Length * 2);

        _line[_lineLength++] = c;
    }
}
