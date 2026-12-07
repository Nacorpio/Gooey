namespace Gooey.Markdown;

/// <summary>A block of a Markdown document: a paragraph, a heading, a list, a code block and so on.</summary>
/// <remarks>
/// <para>A block is created when its first line arrives and keeps its identity for good, so a view can keep one Element per block. While <see cref="IsClosed"/> is <see langword="false"/> the block can still grow: its <see cref="Content"/> gets longer and a container gets more <see cref="Children"/>. Once it is closed, it never changes again.</para>
/// <para>Blocks are created by a <see cref="MarkdownParser"/>. Leaf blocks hold raw text in <see cref="Text"/>: the inline source of a paragraph or heading, the code of a code block, or the HTML of an HTML block. Inline syntax is not parsed here.</para>
/// </remarks>
public sealed class MarkdownBlock
{
    /// <summary>The children of a block that has none.</summary>
    private static readonly MarkdownBlock[] _noChildren = [];

    /// <summary>The children, or <see langword="null"/> until the first one is added.</summary>
    private List<MarkdownBlock>? _children;

    /// <summary>The characters of the content while the block is open.</summary>
    private char[] _buffer = [];

    /// <summary>The number of used characters in <see cref="_buffer"/>.</summary>
    private int _length;

    /// <summary>The content as a string once the block is closed, or <see langword="null"/> while it is open.</summary>
    private string? _text;

    /// <summary>Creates an open block of a kind, as a child of a parent.</summary>
    /// <param name="kind">The kind of the block.</param>
    /// <param name="parent">The block that contains it, or <see langword="null"/> for the document.</param>
    /// <param name="startLine">The 1-based number of the line on which the block starts.</param>
    internal MarkdownBlock(MarkdownBlockKind kind, MarkdownBlock? parent, int startLine)
    {
        Kind = kind;
        Parent = parent;
        StartLine = startLine;
    }

    /// <summary>Gets the kind of the block.</summary>
    public MarkdownBlockKind Kind { get; internal set; }

    /// <summary>Gets the block that contains this one, or <see langword="null"/> for the document.</summary>
    public MarkdownBlock? Parent { get; }

    /// <summary>Gets the 1-based number of the line on which the block starts.</summary>
    public int StartLine { get; }

    /// <summary>Gets whether the block has received its last line and will never change again.</summary>
    public bool IsClosed => !IsOpen;

    /// <summary>Gets the heading level, 1 to 6, of a heading, and 0 for every other block.</summary>
    public int Level { get; internal set; }

    /// <summary>Gets whether a list is ordered. The default is <see langword="false"/>.</summary>
    public bool IsOrdered { get; internal set; }

    /// <summary>Gets the number of the first item of an ordered list, and 0 for every other block.</summary>
    public int Start { get; internal set; }

    /// <summary>Gets whether a list is tight, which means that no blank line separates its items or the blocks of its items. The default is <see langword="true"/>, and the value is final once the list is closed.</summary>
    public bool IsTight { get; internal set; } = true;

    /// <summary>Gets whether a code block is fenced. The default is <see langword="false"/>.</summary>
    public bool IsFenced { get; internal set; }

    /// <summary>Gets the info string of a fenced code block, with backslash escapes resolved, or <see cref="string.Empty"/> when there is none.</summary>
    public string Info { get; internal set; } = string.Empty;

    /// <summary>Gets the blocks that this block contains. The list is empty for leaf blocks.</summary>
    public IReadOnlyList<MarkdownBlock> Children => (IReadOnlyList<MarkdownBlock>?)_children ?? _noChildren;

    /// <summary>Gets the raw text of a leaf block as it is now. For a closed block it is the final text.</summary>
    public ReadOnlySpan<char> Content => _text is not null ? _text : _buffer.AsSpan(0, _length);

    /// <summary>Gets the raw text of a leaf block as a string. It allocates a new string while the block is open, and returns the same string every time once it is closed.</summary>
    public string Text => _text ?? new string(_buffer, 0, _length);

    /// <summary>Gets or sets whether the block can still receive lines.</summary>
    internal bool IsOpen { get; set; } = true;

    /// <summary>Gets or sets whether the last line of the block, or of its last descendant, was blank.</summary>
    internal bool LastLineBlank { get; set; }

    /// <summary>Gets or sets whether the blank-line check has already visited this block.</summary>
    internal bool LastLineChecked { get; set; }

    /// <summary>Gets or sets the bullet character of a bullet list, or the delimiter of an ordered list.</summary>
    internal char Marker { get; set; }

    /// <summary>Gets or sets the column of a list marker, relative to the container it is in.</summary>
    internal int MarkerOffset { get; set; }

    /// <summary>Gets or sets the number of columns that continuation lines of a list item are indented by.</summary>
    internal int Padding { get; set; }

    /// <summary>Gets or sets the character that opens and closes a fenced code block.</summary>
    internal char FenceChar { get; set; }

    /// <summary>Gets or sets the length of the opening fence.</summary>
    internal int FenceLength { get; set; }

    /// <summary>Gets or sets the indentation of the opening fence, which is removed from every line of the code.</summary>
    internal int FenceOffset { get; set; }

    /// <summary>Gets or sets which of the seven HTML block start conditions opened this block.</summary>
    internal int HtmlBlockType { get; set; }

    /// <summary>Gets the last child, or <see langword="null"/> when there is none.</summary>
    internal MarkdownBlock? LastChild => _children is { Count: > 0 } ? _children[^1] : null;

    /// <summary>Gets the number of children.</summary>
    internal int ChildCount => _children?.Count ?? 0;

    /// <summary>Gets the number of characters of content so far.</summary>
    internal int ContentLength => _length;

    /// <summary>Gets the content so far, for editing in place.</summary>
    internal Span<char> MutableContent => _buffer.AsSpan(0, _length);

    /// <summary>Adds a child as the last one.</summary>
    /// <param name="child">The child to add.</param>
    internal void AddChild(MarkdownBlock child) => (_children ??= []).Add(child);

    /// <summary>Removes the last child.</summary>
    internal void RemoveLastChild() => _children!.RemoveAt(_children.Count - 1);

    /// <summary>Appends characters to the content.</summary>
    /// <param name="text">The characters to append.</param>
    internal void AppendContent(ReadOnlySpan<char> text)
    {
        Reserve(text.Length);
        text.CopyTo(_buffer.AsSpan(_length));
        _length += text.Length;
    }

    /// <summary>Appends one character to the content.</summary>
    /// <param name="c">The character to append.</param>
    internal void AppendContent(char c)
    {
        Reserve(1);
        _buffer[_length++] = c;
    }

    /// <summary>Replaces the content.</summary>
    /// <param name="text">The new content.</param>
    internal void ReplaceContent(ReadOnlySpan<char> text)
    {
        _length = 0;
        AppendContent(text);
    }

    /// <summary>Removes characters from the start of the content.</summary>
    /// <param name="count">The number of characters to remove.</param>
    internal void RemoveContentStart(int count)
    {
        _buffer.AsSpan(count, _length - count).CopyTo(_buffer);
        _length -= count;
    }

    /// <summary>Cuts the content to a shorter length.</summary>
    /// <param name="length">The new length, which is at most the current one.</param>
    internal void SetContentLength(int length) => _length = length;

    /// <summary>Fixes the content as the text of the block and frees the buffer.</summary>
    internal void SealContent()
    {
        _text = _length == 0 ? string.Empty : new string(_buffer, 0, _length);
        _buffer = [];
        _length = 0;
    }

    /// <summary>Makes room for more characters in the buffer.</summary>
    /// <param name="extra">The number of characters about to be added.</param>
    private void Reserve(int extra)
    {
        var needed = _length + extra;
        if (needed > _buffer.Length)
            Array.Resize(ref _buffer, Math.Max(needed, Math.Max(_buffer.Length * 2, 64)));
    }
}
