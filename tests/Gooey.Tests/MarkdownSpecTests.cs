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
}
