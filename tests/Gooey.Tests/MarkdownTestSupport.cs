using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using Gooey.Markdown;

/// <summary>One example of the CommonMark specification.</summary>
/// <param name="Number">The 1-based number of the example in the specification.</param>
/// <param name="Section">The title of the section that the example is in.</param>
/// <param name="Markdown">The Markdown input.</param>
/// <param name="Html">The HTML that the specification gives as the result.</param>
internal sealed record SpecExample(int Number, string Section, string Markdown, string Html);

/// <summary>Helpers that the Markdown tests share: the specification examples, a tree dump and a block-only HTML renderer.</summary>
internal static partial class MarkdownTestSupport
{
    /// <summary>The line that opens an example in the specification.</summary>
    private const string ExampleStart = "```````````````````````````````` example";

    /// <summary>The line that closes an example in the specification.</summary>
    private const string ExampleEnd = "````````````````````````````````";

    /// <summary>Reads the examples of the CommonMark specification, which sits next to this source file.</summary>
    /// <param name="sourcePath">The path of this source file, which the compiler fills in.</param>
    /// <returns>The examples, in the order of the specification.</returns>
    public static IReadOnlyList<SpecExample> LoadSpecExamples([CallerFilePath] string sourcePath = "")
    {
        var path = Path.Combine(Path.GetDirectoryName(sourcePath)!, "Markdown", "commonmark-spec-0.31.2.txt");
        var examples = new List<SpecExample>();
        var section = string.Empty;
        var markdown = new StringBuilder();
        var html = new StringBuilder();
        var state = 0;

        foreach (var line in File.ReadLines(path))
        {
            switch (state)
            {
                case 0 when line == ExampleStart:
                    state = 1;
                    markdown.Clear();
                    html.Clear();
                    break;
                case 0 when line.StartsWith('#'):
                    section = line.TrimStart('#').Trim();
                    break;
                case 1 when line == ".":
                    state = 2;
                    break;
                case 1:
                    markdown.Append(line.Replace('→', '\t')).Append('\n');
                    break;
                case 2 when line == ExampleEnd:
                    examples.Add(new(examples.Count + 1, section, markdown.ToString(), html.ToString()));
                    state = 0;
                    break;
                case 2:
                    html.Append(line.Replace('→', '\t')).Append('\n');
                    break;
            }
        }

        return examples;
    }

    /// <summary>Writes the tree of a parser as indented text, with every property that the parser decides.</summary>
    /// <param name="parser">The parser to dump.</param>
    /// <returns>One line for each block and each link reference definition.</returns>
    public static string Dump(MarkdownParser parser)
    {
        var builder = new StringBuilder();
        foreach (var block in parser.Blocks)
            DumpBlock(builder, block, 0);

        foreach (var (label, definition) in parser.Definitions.OrderBy(static pair => pair.Key, StringComparer.Ordinal))
            builder.Append("definition ").Append(label).Append(" -> ").Append(definition.Destination).Append(" | ").Append(definition.Title ?? "(none)").Append('\n');

        return builder.ToString();
    }

    /// <summary>Renders only the block structure as HTML, in the way of the CommonMark reference renderer, with the raw text of paragraphs and headings escaped but otherwise unchanged.</summary>
    /// <param name="parser">The parser to render.</param>
    /// <param name="hasInlineSyntax">Receives whether a paragraph or heading holds text that inline parsing could change, so that the HTML cannot be compared with the specification.</param>
    /// <returns>The HTML.</returns>
    public static string RenderBlocks(MarkdownParser parser, out bool hasInlineSyntax)
    {
        var renderer = new BlockHtmlRenderer();
        foreach (var block in parser.Blocks)
            renderer.Render(block, null);

        hasInlineSyntax = renderer.HasInlineSyntax;

        return renderer.Output.ToString();
    }

    /// <summary>Reduces HTML to its block structure: the sequence of block tags and the text of code blocks, with all inline markup and paragraph text left out.</summary>
    /// <param name="html">The HTML of the specification, or the HTML that <see cref="RenderBlocks"/> wrote.</param>
    /// <returns>The block tags in order, with each code block's content between them.</returns>
    public static string BlockSignature(string html)
    {
        var builder = new StringBuilder();
        var index = 0;
        foreach (Match match in BlockTag().Matches(html))
        {
            if (match.Index < index)
                continue;

            var name = match.Groups["name"].Value;
            if (!match.Groups["close"].Success && name == "pre")
            {
                var end = html.IndexOf("</pre>", match.Index, StringComparison.Ordinal);
                var open = html.IndexOf('>', html.IndexOf("<code", match.Index, StringComparison.Ordinal)) + 1;
                builder.Append("<pre>").Append(html.AsSpan(open, html.LastIndexOf("</code>", end, StringComparison.Ordinal) - open)).Append("</pre>");
                index = end + "</pre>".Length;
                continue;
            }

            builder.Append('<').Append(match.Groups["close"].Value).Append(name == "ol" && match.Value.Contains("start") ? match.Value[1..^1] : name).Append('>');
            index = match.Index + match.Length;
        }

        return builder.ToString();
    }

    /// <summary>Matches the tags that open or close a block.</summary>
    /// <returns>The regular expression.</returns>
    [GeneratedRegex(@"<(?<close>/?)(?<name>p|h[1-6]|hr|pre|blockquote|ul|ol|li)\b[^>]*>")]
    private static partial Regex BlockTag();

    /// <summary>Writes one block and its children.</summary>
    /// <param name="builder">The text so far.</param>
    /// <param name="block">The block to write.</param>
    /// <param name="depth">The nesting depth of the block.</param>
    private static void DumpBlock(StringBuilder builder, MarkdownBlock block, int depth)
    {
        builder.Append(' ', depth * 2).Append(block.Kind);
        if (block.Level > 0)
            builder.Append(" level=").Append(block.Level);

        if (block.Kind == MarkdownBlockKind.List)
            builder.Append(block.IsOrdered ? " ordered start=" + block.Start : " bullet").Append(block.IsTight ? " tight" : " loose");

        if (block.IsFenced)
            builder.Append(" fenced info=").Append(block.Info);

        if (block.Children.Count == 0 && block.Kind is not (MarkdownBlockKind.ThematicBreak or MarkdownBlockKind.Document))
            builder.Append(" \"").Append(block.Text.Replace("\n", "\\n")).Append('"');

        builder.Append('\n');
        foreach (var child in block.Children)
            DumpBlock(builder, child, depth + 1);
    }

    /// <summary>Renders blocks as HTML for comparison with the specification.</summary>
    private sealed class BlockHtmlRenderer
    {
        /// <summary>Gets the HTML so far.</summary>
        public StringBuilder Output { get; } = new();

        /// <summary>Gets whether any text could hold inline syntax.</summary>
        public bool HasInlineSyntax { get; private set; }

        /// <summary>Renders a block and its children.</summary>
        /// <param name="block">The block to render.</param>
        /// <param name="parent">The block that contains it, or <see langword="null"/> at the top level.</param>
        public void Render(MarkdownBlock block, MarkdownBlock? parent)
        {
            switch (block.Kind)
            {
                case MarkdownBlockKind.Paragraph:
                    if (parent?.Parent is { Kind: MarkdownBlockKind.List, IsTight: true })
                    {
                        Output.Append(InlineText(block.Text));
                        break;
                    }

                    Cr();
                    Output.Append("<p>").Append(InlineText(block.Text)).Append("</p>");
                    Cr();
                    break;

                case MarkdownBlockKind.Heading:
                    Cr();
                    Output.Append("<h").Append(block.Level).Append('>').Append(InlineText(block.Text)).Append("</h").Append(block.Level).Append('>');
                    Cr();
                    break;

                case MarkdownBlockKind.ThematicBreak:
                    Cr();
                    Output.Append("<hr />");
                    Cr();
                    break;

                case MarkdownBlockKind.CodeBlock:
                    Cr();
                    Output.Append("<pre><code");
                    var language = block.Info.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
                    if (language is not null)
                        Output.Append(" class=\"language-").Append(Escape(language)).Append('"');

                    Output.Append('>').Append(Escape(block.Text)).Append("</code></pre>");
                    Cr();
                    break;

                case MarkdownBlockKind.HtmlBlock:
                    Cr();
                    Output.Append(block.Text);
                    Cr();
                    break;

                case MarkdownBlockKind.BlockQuote:
                    Cr();
                    Output.Append("<blockquote>");
                    Cr();
                    RenderChildren(block);
                    Cr();
                    Output.Append("</blockquote>");
                    Cr();
                    break;

                case MarkdownBlockKind.List:
                    Cr();
                    var tag = block.IsOrdered ? "ol" : "ul";
                    Output.Append('<').Append(tag);
                    if (block.IsOrdered && block.Start != 1)
                        Output.Append(" start=\"").Append(block.Start).Append('"');

                    Output.Append('>');
                    Cr();
                    RenderChildren(block);
                    Cr();
                    Output.Append("</").Append(tag).Append('>');
                    Cr();
                    break;

                case MarkdownBlockKind.ListItem:
                    Output.Append("<li>");
                    RenderChildren(block);
                    Output.Append("</li>");
                    Cr();
                    break;
            }
        }

        /// <summary>Renders the children of a block.</summary>
        /// <param name="block">The container.</param>
        private void RenderChildren(MarkdownBlock block)
        {
            foreach (var child in block.Children)
                Render(child, block);
        }

        /// <summary>Starts a new line unless the output is at the start of one.</summary>
        private void Cr()
        {
            if (Output.Length > 0 && Output[^1] != '\n')
                Output.Append('\n');
        }

        /// <summary>Escapes the raw text of a paragraph or heading, and notes whether inline parsing could change it.</summary>
        /// <param name="text">The raw text.</param>
        /// <returns>The escaped text, with trailing spaces removed from each line.</returns>
        private string InlineText(string text)
        {
            var lines = text.Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                if (i < lines.Length - 1 && lines[i].EndsWith("  ", StringComparison.Ordinal))
                    HasInlineSyntax = true;

                lines[i] = lines[i].TrimEnd(' ');
            }

            if (text.AsSpan().IndexOfAny("\\&<*_[]`!") >= 0)
                HasInlineSyntax = true;

            return Escape(string.Join('\n', lines));
        }

        /// <summary>Escapes the characters that HTML needs escaped in text.</summary>
        /// <param name="text">The text.</param>
        /// <returns>The escaped text.</returns>
        private static string Escape(string text) => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
    }
}
