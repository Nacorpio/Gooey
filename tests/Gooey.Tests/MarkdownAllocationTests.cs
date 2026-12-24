using Gooey.Markdown;

/// <summary>Tests that appending text to the Markdown parser allocates nothing in steady state.</summary>
public sealed class MarkdownAllocationTests
{
    /// <summary>The number of rounds to measure, of which the smallest counts.</summary>
    private const int Rounds = 8;

    /// <summary>The length of the line that grows the buffers of the parser before measuring, which leaves them room for every round.</summary>
    private const int WarmUp = 400_000;

    /// <summary>Checks that tokens that extend an open paragraph allocate nothing once its buffers have grown.</summary>
    [Test]
    public async Task Appending_tokens_to_an_open_paragraph_allocates_nothing()
    {
        var parser = new MarkdownParser();
        parser.Append("A paragraph that is still streaming in\n");
        var tokens = Tokens("word word word\n", 400);
        parser.Append(new string('x', WarmUp));
        parser.Append("\n");
        Measure(parser, tokens);

        var bytes = Measure(parser, tokens);

        await Assert.That(bytes).IsEqualTo(0);
    }

    /// <summary>Checks that lines of an open fenced code block, which end in line feeds, allocate nothing.</summary>
    [Test]
    public async Task Appending_lines_to_an_open_code_block_allocates_nothing()
    {
        var parser = new MarkdownParser();
        parser.Append("```csharp\n");
        parser.Append(new string('x', WarmUp));
        parser.Append("\n");
        var tokens = Tokens("var x = 1;\n", 400);
        Measure(parser, tokens);

        var bytes = Measure(parser, tokens);

        await Assert.That(bytes).IsEqualTo(0);
    }

    /// <summary>Checks that lines of an open list item, which are parsed for block starts, allocate nothing.</summary>
    [Test]
    public async Task Appending_lines_to_an_open_list_item_allocates_nothing()
    {
        var parser = new MarkdownParser();
        parser.Append("> - first\n>   ");
        parser.Append(new string('x', WarmUp));
        parser.Append("\n");
        var tokens = Tokens(">   more text of the item\n", 400);
        Measure(parser, tokens);

        var bytes = Measure(parser, tokens);

        await Assert.That(bytes).IsEqualTo(0);
    }

    /// <summary>Checks that tokens that do not end a line, which only grow the pending line, allocate nothing.</summary>
    [Test]
    public async Task Appending_tokens_that_do_not_end_a_line_allocates_nothing()
    {
        var parser = new MarkdownParser();
        parser.Append("A paragraph that is still streaming in\n");
        parser.Append(new string('x', WarmUp));
        parser.Append("\n");
        var tokens = Tokens("tok ", 400);
        Measure(parser, tokens, "\n");

        var bytes = Measure(parser, tokens, "\n");

        await Assert.That(bytes).IsEqualTo(0);
    }

    /// <summary>Checks that a stream of model-sized tokens that mixes words, line endings and a list allocates nothing while the same blocks stay open.</summary>
    [Test]
    public async Task Appending_a_mixed_token_stream_to_an_open_list_allocates_nothing()
    {
        var parser = new MarkdownParser();
        parser.Append("- first item\n  ");
        parser.Append(new string('x', WarmUp));
        parser.Append("\n");
        string[] tokens = ["  more", " words", " of", " the", " item", ",", " and", " more", "\n"];
        Measure(parser, tokens);

        var bytes = Measure(parser, tokens);

        await Assert.That(bytes).IsEqualTo(0);
    }

    /// <summary>Checks that reading the content of an open block as a span allocates nothing.</summary>
    [Test]
    public async Task Reading_the_content_of_an_open_block_as_a_span_allocates_nothing()
    {
        var parser = new MarkdownParser();
        parser.Append("A paragraph that is still streaming in\n");
        var block = parser.Blocks[0];
        var length = 0;
        for (var i = 0; i < 100; i++)
            length += block.Content.Length;

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 100; i++)
            length += block.Content.Length + parser.PendingText.Length;

        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(bytes).IsEqualTo(0);
        await Assert.That(length).IsGreaterThan(0);
    }

    /// <summary>Makes an array of identical tokens.</summary>
    /// <param name="token">The token.</param>
    /// <param name="count">The number of tokens.</param>
    /// <returns>The tokens.</returns>
    private static string[] Tokens(string token, int count) => Enumerable.Repeat(token, count).ToArray();

    /// <summary>Appends tokens over several rounds and finds the smallest number of bytes that a round allocated.</summary>
    /// <param name="parser">The parser to append to.</param>
    /// <param name="tokens">The tokens to append in each round.</param>
    /// <param name="lineEnd">Text that ends the line after each round, outside the measurement, or <see langword="null"/> for none.</param>
    /// <returns>The number of bytes allocated by the quietest round.</returns>
    private static long Measure(MarkdownParser parser, string[] tokens, string? lineEnd = null)
    {
        var smallest = long.MaxValue;
        for (var round = 0; round < Rounds; round++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            foreach (var token in tokens)
                parser.Append(token.AsSpan());

            smallest = Math.Min(smallest, GC.GetAllocatedBytesForCurrentThread() - before);
            if (lineEnd is not null)
                parser.Append(lineEnd.AsSpan());
        }

        return smallest;
    }
}
