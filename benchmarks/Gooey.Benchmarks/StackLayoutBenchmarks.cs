namespace Gooey.Benchmarks;

/// <summary>Benchmarks <see cref="StackLayout"/> on a column of 1,000 rows of 10 Boxes, 11,001 Elements.</summary>
public class StackLayoutBenchmarks : LayoutBenchmark
{
    /// <inheritdoc/>
    protected override Element Build(Window window)
    {
        var column = window.AddGroup();
        column.Layout = new StackLayout { Alignment = LayoutAlignment.Stretch };
        for (var row = 0; row < 1000; row++)
        {
            var group = column.AddGroup();
            group.Layout = new StackLayout { Axis = LayoutAxis.Horizontal, Alignment = LayoutAlignment.Center };
            for (var cell = 0; cell < 10; cell++)
                group.AddBox(new Rect(0f, 0f, 20f + (cell * 3f), 12f + (row % 5)), Color.Black);
        }

        return column;
    }
}
