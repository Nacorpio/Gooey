using BenchmarkDotNet.Attributes;

namespace Gooey.Benchmarks;

/// <summary>Benchmarks Texts that wrap (<see cref="LayoutBenchmark.Relayout"/> keeps the width, and <see cref="RelayoutAtANewWidth"/> changes it), on a column of 300 paragraphs of 300 characters, 301 Elements.</summary>
public class WrappedTextBenchmarks : LayoutBenchmark
{
    /// <summary>The widths the column alternates between, so that every Text breaks into lines again.</summary>
    private static readonly float[] _widths = [600f, 640f];

    /// <summary>The column.</summary>
    private Box _column;

    /// <summary>The number of times the width changed.</summary>
    private int _changes;

    /// <summary>Changes the width of the column, so that every Text breaks into lines again, and runs the frame.</summary>
    [Benchmark]
    public void RelayoutAtANewWidth()
    {
        _column.Bounds = new Rect(0f, 0f, _widths[++_changes % _widths.Length], 0f);
        Scene.RenderFrame();
    }

    /// <inheritdoc/>
    protected override Element Build(Window window)
    {
        _column = window.AddBox(new Rect(0f, 0f, _widths[0], 0f), Color.White);
        _column.Layout = new StackLayout { Alignment = LayoutAlignment.Stretch };
        for (var paragraph = 0; paragraph < 300; paragraph++)
            _column.AddText(default, Paragraph(paragraph), BenchmarkScene.Font, Color.Black);

        return _column;
    }

    /// <summary>Makes a paragraph of words of different lengths.</summary>
    /// <param name="index">The index of the paragraph, which decides its words.</param>
    /// <returns>The paragraph.</returns>
    private static string Paragraph(int index)
    {
        var text = new System.Text.StringBuilder();
        for (var word = 0; text.Length < 300; word++)
            text.Append('x', 2 + ((index + (word * 5)) % 9)).Append(' ');

        return text.ToString();
    }
}
