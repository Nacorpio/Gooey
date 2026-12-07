namespace Gooey.Benchmarks;

/// <summary>Benchmarks <see cref="FlexLayout"/> on a column of 100 wrapping rows of 40 growing and shrinking Boxes, 4,101 Elements.</summary>
public class FlexLayoutBenchmarks : LayoutBenchmark
{
    /// <inheritdoc/>
    protected override Element Build(Window window)
    {
        var column = window.AddGroup();
        column.Layout = new FlexLayout { Axis = LayoutAxis.Vertical, Alignment = LayoutAlignment.Stretch };
        for (var row = 0; row < 100; row++)
        {
            var wrapping = column.AddGroup();
            wrapping.Layout = new FlexLayout { Wrap = true, ColumnGap = 4f, RowGap = 4f, Justification = LayoutDistribution.SpaceBetween };
            for (var cell = 0; cell < 40; cell++)
            {
                Element box = wrapping.AddBox(new Rect(0f, 0f, 0f, 16f + (cell % 4)), Color.Black);
                box.SetLayoutValue(FlexLayout.Basis, 60f + ((cell % 7) * 20f));
                box.SetLayoutValue(FlexLayout.Grow, 1f + (cell % 3));
            }
        }

        return column;
    }
}
