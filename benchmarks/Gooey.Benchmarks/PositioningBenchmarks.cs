namespace Gooey.Benchmarks;

/// <summary>Benchmarks positioning on 3,000 Boxes, a third relative, a tenth absolute with a z-index, 3,001 Elements.</summary>
public class PositioningBenchmarks : LayoutBenchmark
{
    /// <inheritdoc/>
    protected override Element Build(Window window)
    {
        var container = window.AddGroup();
        container.Layout = new FlexLayout { Wrap = true, ColumnGap = 2f, RowGap = 2f };
        container.Positioning = Positioning.Relative;
        for (var i = 0; i < 3000; i++)
        {
            var box = container.AddBox(new Rect(0f, 0f, 24f, 16f), Color.Black);
            if (i % 10 == 0)
            {
                box.Positioning = Positioning.Absolute;
                box.Offsets = new PositionOffsets(Start: i % 600, Top: i % 300);
                box.ZIndex = i % 7;
            }
            else if (i % 3 == 0)
            {
                box.Positioning = Positioning.Relative;
                box.Offsets = new PositionOffsets(Start: 3f, Top: -2f);
            }
        }

        return container;
    }
}
