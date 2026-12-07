using Gooey.Markdown;

/// <summary>Tests that the Markdown parser gives the same result however its input is split, and that closed blocks never change.</summary>
public sealed class MarkdownIncrementalTests
{
    /// <summary>A document with every kind of block.</summary>
    private const string Sample = "# Title\n\nSome *text*\nover two lines.\n\n> quote\n> more\n\n- one\n- two\n  - nested\n\n```csharp\ncode\n```\n\n    indented\n\n<div>\nhtml\n</div>\n\n---\n[foo]: /url\n";

    /// <summary>Checks that blocks closed by later lines are the same objects, with the same text, as before.</summary>
    [Test]
    public async Task Closed_blocks_keep_their_identity_and_never_change()
    {
        var parser = new MarkdownParser();
        parser.Append("# Title\n\nFirst paragraph\n\nSecond\n");
        var heading = parser.Blocks[0];
        var first = parser.Blocks[1];
        var second = parser.Blocks[2];
        var firstText = first.Text;

        parser.Append("paragraph grows\n\n- item\n");

        await Assert.That(parser.Blocks[0]).IsSameReferenceAs(heading);
        await Assert.That(parser.Blocks[1]).IsSameReferenceAs(first);
        await Assert.That(parser.Blocks[2]).IsSameReferenceAs(second);
        await Assert.That(first.IsClosed).IsTrue();
        await Assert.That(first.Text).IsSameReferenceAs(firstText);
        await Assert.That(second.IsClosed).IsTrue();
        await Assert.That(second.Text).IsEqualTo("Second\nparagraph grows");
    }

    /// <summary>Checks that only the last block is open while text streams in, and that appending grows that same block.</summary>
    [Test]
    public async Task Only_the_last_block_is_open_and_appending_grows_it_in_place()
    {
        var parser = new MarkdownParser();
        parser.Append("one\n\ntwo\n");
        var open = parser.Blocks[1];

        parser.Append("three\n");

        await Assert.That(parser.Blocks[0].IsClosed).IsTrue();
        await Assert.That(parser.Blocks[1]).IsSameReferenceAs(open);
        await Assert.That(open.IsClosed).IsFalse();
        await Assert.That(open.Content.ToString()).IsEqualTo("two\nthree\n");
    }

    /// <summary>Checks that the text of a line that has not ended is held back, and becomes part of the block when the line ends.</summary>
    [Test]
    public async Task The_text_of_an_unfinished_line_is_pending_until_the_line_ends()
    {
        var parser = new MarkdownParser();
        parser.Append("# Head\npart");

        var pending = parser.PendingText.ToString();
        parser.Append("ial\n");

        await Assert.That(pending).IsEqualTo("part");
        await Assert.That(parser.PendingText.Length).IsEqualTo(0);
        await Assert.That(parser.Blocks[1].Text).IsEqualTo("partial\n");
    }

    /// <summary>Checks that a carriage return and line feed pair that is split between two appends counts as one line ending.</summary>
    [Test]
    public async Task A_carriage_return_and_line_feed_split_between_appends_is_one_line_ending()
    {
        var parser = new MarkdownParser();
        parser.Append("a\r");
        parser.Append("\nb\r\n");
        parser.Append("\nc");
        parser.Complete();

        await Assert.That(string.Join("|", parser.Blocks.Select(static block => block.Text))).IsEqualTo("a\nb|c");
    }

    /// <summary>Checks that every split of the sample into two appends gives the tree of the single append.</summary>
    [Test]
    public async Task Splitting_a_document_at_every_position_gives_the_same_tree()
    {
        var expected = Dump(Sample, Sample.Length);

        for (var split = 1; split < Sample.Length; split++)
            await Assert.That(Dump(Sample, split)).IsEqualTo(expected);
    }

    /// <summary>Checks that appending one character at a time gives the tree of the single append.</summary>
    [Test]
    public async Task Appending_one_character_at_a_time_gives_the_same_tree()
    {
        var parser = new MarkdownParser();
        foreach (var c in Sample)
            parser.Append(c.ToString());

        parser.Complete();

        await Assert.That(MarkdownTestSupport.Dump(parser)).IsEqualTo(Dump(Sample, Sample.Length));
    }

    /// <summary>Checks that splitting every example of the CommonMark specification at every position gives the tree of the single append.</summary>
    [Test]
    public async Task Splitting_every_commonmark_example_at_every_position_gives_the_same_tree()
    {
        var examples = MarkdownTestSupport.LoadSpecExamples();
        var failures = new List<string>();

        foreach (var example in examples)
        {
            var text = example.Markdown;
            var expected = Dump(text, text.Length);
            for (var split = 1; split < text.Length; split++)
            {
                if (Dump(text, split) != expected)
                {
                    failures.Add($"Example {example.Number} split at {split}");
                    break;
                }
            }

            var single = new MarkdownParser();
            foreach (var c in text)
                single.Append(c.ToString());

            single.Complete();
            if (MarkdownTestSupport.Dump(single) != expected)
                failures.Add($"Example {example.Number} appended one character at a time");
        }

        await Assert.That(examples.Count).IsGreaterThan(600);
        await Assert.That(failures).IsEmpty();
    }

    /// <summary>Checks that appending to a completed parser is refused until it is reset.</summary>
    [Test]
    public async Task Appending_to_a_completed_parser_throws_until_it_is_reset()
    {
        var parser = MarkdownParser.Parse("done");

        await Assert.That(() => parser.Append("more")).Throws<InvalidOperationException>();

        parser.Reset();
        parser.Append("again\n");
        parser.Complete();

        await Assert.That(parser.Blocks.Single().Text).IsEqualTo("again");
    }

    /// <summary>Checks that a parser that is reset in the middle of a fenced code block and an unfinished line parses the next document as a new parser does.</summary>
    [Test]
    public async Task A_parser_reset_in_the_middle_of_a_block_parses_like_a_new_one()
    {
        var parser = new MarkdownParser();
        parser.Append("> ```\n> code\n  - half a li");
        parser.Reset();

        parser.Append(Sample);
        parser.Complete();

        await Assert.That(MarkdownTestSupport.Dump(parser)).IsEqualTo(Dump(Sample, Sample.Length));
    }

    /// <summary>Checks that completing a parser closes every block, including nested ones.</summary>
    [Test]
    public async Task Completing_a_parser_closes_every_block()
    {
        var parser = new MarkdownParser();
        parser.Append("> - item\n>   more");

        parser.Complete();

        var all = new List<MarkdownBlock>();
        Collect(parser.Document, all);

        await Assert.That(all.All(static block => block.IsClosed)).IsTrue();
    }

    /// <summary>Parses text in two appends.</summary>
    /// <param name="text">The text.</param>
    /// <param name="split">The index at which the second append starts.</param>
    /// <returns>The dump of the completed parser.</returns>
    private static string Dump(string text, int split)
    {
        var parser = new MarkdownParser();
        parser.Append(text.AsSpan(0, split));
        parser.Append(text.AsSpan(split));
        parser.Complete();

        return MarkdownTestSupport.Dump(parser);
    }

    /// <summary>Collects a block and all its descendants.</summary>
    /// <param name="block">The block.</param>
    /// <param name="into">The list to add to.</param>
    private static void Collect(MarkdownBlock block, List<MarkdownBlock> into)
    {
        into.Add(block);
        foreach (var child in block.Children)
            Collect(child, into);
    }
}
