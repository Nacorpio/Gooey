using Gooey.Markdown;

/// <summary>Tests the block structure of the Markdown parser against the examples of the CommonMark specification.</summary>
public sealed class MarkdownSpecTests
{
    /// <summary>Checks that the HTML of the block structure equals the specification for every example whose paragraphs hold no inline syntax.</summary>
    /// <remarks>The parser reads blocks only. Examples whose paragraph or heading text could be changed by inline parsing are left out, because their expected HTML needs the inline parser.</remarks>
    [Test]
    public async Task Block_structure_matches_the_commonmark_examples_without_inline_syntax()
    {
        var examples = MarkdownTestSupport.LoadSpecExamples();
        var compared = 0;
        var failures = new List<string>();

        foreach (var example in examples)
        {
            var parser = MarkdownParser.Parse(example.Markdown);
            var html = MarkdownTestSupport.RenderBlocks(parser, out var hasInlineSyntax);
            if (hasInlineSyntax || example.Markdown.Contains('&'))
                continue;

            compared++;
            if (html != example.Html)
                failures.Add($"Example {example.Number} ({example.Section}): expected {example.Html.Replace("\n", "\\n")} but was {html.Replace("\n", "\\n")}");
        }

        Console.WriteLine($"Compared {compared} of {examples.Count} CommonMark examples.");

        await Assert.That(failures).IsEmpty();
        await Assert.That(compared).IsGreaterThan(250);
    }

    /// <summary>Checks that the block tags, the code and the list numbers of every example equal the specification, whatever inline syntax the paragraphs hold.</summary>
    /// <remarks>The parser leaves inline syntax to ticket 02, so this test compares only the block structure: the tags of blocks in order, and the text of code blocks. Examples with HTML blocks, whose raw HTML the signature cannot tell from block tags, are compared by the first test only.</remarks>
    [Test]
    public async Task Block_structure_matches_every_commonmark_example_whatever_its_inline_syntax()
    {
        var examples = MarkdownTestSupport.LoadSpecExamples();
        var compared = 0;
        var failures = new List<string>();

        foreach (var example in examples)
        {
            var parser = MarkdownParser.Parse(example.Markdown);
            var html = MarkdownTestSupport.RenderBlocks(parser, out _);
            if (parser.Document.Children.Any(static block => HasHtmlBlock(block)) || example.Section is "Raw HTML" or "HTML blocks")
                continue;

            compared++;
            var expected = MarkdownTestSupport.BlockSignature(example.Html);
            var actual = MarkdownTestSupport.BlockSignature(html);
            if (expected != actual)
                failures.Add($"Example {example.Number} ({example.Section}): expected {expected.Replace("\n", "\\n")} but was {actual.Replace("\n", "\\n")}");
        }

        Console.WriteLine($"Compared the block structure of {compared} of {examples.Count} CommonMark examples.");

        await Assert.That(failures).IsEmpty();
        await Assert.That(compared).IsGreaterThan(550);
    }

    /// <summary>Finds whether a block or a descendant is an HTML block.</summary>
    /// <param name="block">The block to search.</param>
    /// <returns><see langword="true"/> when an HTML block is in the tree.</returns>
    private static bool HasHtmlBlock(MarkdownBlock block) => block.Kind == MarkdownBlockKind.HtmlBlock || block.Children.Any(HasHtmlBlock);
}
