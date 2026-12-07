namespace Gooey.Markdown;

/// <summary>The kind of a <see cref="MarkdownBlock"/>.</summary>
public enum MarkdownBlockKind
{
    /// <summary>The root of a document. It holds the top-level blocks.</summary>
    Document,

    /// <summary>A paragraph of text. Its <see cref="MarkdownBlock.Text"/> is the raw inline source.</summary>
    Paragraph,

    /// <summary>An ATX or setext heading. Its <see cref="MarkdownBlock.Level"/> is 1 to 6.</summary>
    Heading,

    /// <summary>A thematic break, such as <c>---</c>.</summary>
    ThematicBreak,

    /// <summary>A block quote. It holds the quoted blocks.</summary>
    BlockQuote,

    /// <summary>A bullet or ordered list. It holds list items.</summary>
    List,

    /// <summary>One item of a list. It holds the blocks of the item.</summary>
    ListItem,

    /// <summary>An indented or fenced code block. Its <see cref="MarkdownBlock.Text"/> is the code.</summary>
    CodeBlock,

    /// <summary>A block of raw HTML. Its <see cref="MarkdownBlock.Text"/> is the HTML, kept as written.</summary>
    HtmlBlock,
}
