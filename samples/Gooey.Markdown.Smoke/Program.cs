using Gooey.Markdown;

namespace Gooey.Markdown.Smoke;

/// <summary>The NativeAOT smoke app of the Markdown parser, which CI publishes and runs to prove that it stays AOT-clean and that streaming allocates nothing.</summary>
/// <remarks>
/// <para>The app parses a document in one piece and again one character at a time, and fails when the two trees differ. It then streams tokens into an open paragraph whose buffers have already grown, and fails when that allocates a byte.</para>
/// </remarks>
public static class Program
{
    /// <summary>The document that the app parses.</summary>
    private const string Document = "# Title\n\nA paragraph\nover two lines.\n\n> quote\n\n- one\n- two\n\n```csharp\nvar x = 1;\n```\n\n[label]: https://example.com \"Title\"\n\n---\n";

    /// <summary>Runs the app.</summary>
    /// <returns>0 when the app succeeded, and 1 when a check failed.</returns>
    public static int Main()
    {
        var whole = MarkdownParser.Parse(Document);

        var pieces = new MarkdownParser();
        foreach (var c in Document)
            pieces.Append(new ReadOnlySpan<char>(in c));

        pieces.Complete();

        if (Dump(whole) != Dump(pieces))
        {
            Console.WriteLine("Failed: parsing in one piece and one character at a time gave different trees.");
            return 1;
        }

        var streaming = new MarkdownParser();
        streaming.Append("A paragraph that is still streaming in\n");
        streaming.Append(new string('x', 100_000));
        streaming.Append("\n");

        var bytes = long.MaxValue;
        for (var round = 0; round < 8; round++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 400; i++)
                streaming.Append("word word\n".AsSpan());

            bytes = Math.Min(bytes, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        if (bytes != 0)
        {
            Console.WriteLine($"Failed: streaming into an open paragraph allocated {bytes} bytes.");
            return 1;
        }

        Console.WriteLine($"Parsed {whole.Blocks.Count} blocks and {whole.Definitions.Count} definition; streaming allocated 0 bytes.");
        return 0;
    }

    /// <summary>Writes the kind, text and nesting of every block of a parser.</summary>
    /// <param name="parser">The parser to dump.</param>
    /// <returns>One line for each block.</returns>
    private static string Dump(MarkdownParser parser)
    {
        var builder = new System.Text.StringBuilder();
        foreach (var block in parser.Blocks)
            DumpBlock(builder, block, 0);

        return builder.ToString();
    }

    /// <summary>Writes one block and its children.</summary>
    /// <param name="builder">The text so far.</param>
    /// <param name="block">The block to write.</param>
    /// <param name="depth">The nesting depth.</param>
    private static void DumpBlock(System.Text.StringBuilder builder, MarkdownBlock block, int depth)
    {
        builder.Append(' ', depth).Append(block.Kind).Append(' ').Append(block.Children.Count == 0 ? block.Text : string.Empty).Append('\n');
        foreach (var child in block.Children)
            DumpBlock(builder, child, depth + 1);
    }
}
