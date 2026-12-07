using BenchmarkDotNet.Attributes;

namespace Gooey.Benchmarks;

/// <summary>Benchmarks a virtualized list of 100,000 items of different heights in a view of 1080 pixels.</summary>
public class VirtualListBenchmarks : LayoutBenchmark
{
    /// <summary>The number of different places the view is moved to.</summary>
    private const int Places = 64;

    /// <summary>The scrolling Box.</summary>
    private Box _scroller;

    /// <summary>The number of times the view moved.</summary>
    private int _moves;

    /// <summary>Moves the view by about two thirds of a page, over the same places again and again, so that rows come and go as when a person scrolls, and runs the frame.</summary>
    [Benchmark]
    public void Scroll()
    {
        _scroller.ScrollOffset = new Point(0f, ++_moves % Places * 700f);
        Scene.RenderFrame();
    }

    /// <inheritdoc/>
    protected override Element Build(Window window)
    {
        _scroller = window.AddBox(new Rect(0f, 0f, 1920f, 1080f), Color.White);
        _scroller.Overflow = Overflow.Scroll;
        var items = new SignalCollection<Item>(Enumerable.Range(0, 100_000).Select(static index => new Item(20f + (index % 50))));
        var list = _scroller.MountVirtual(items, RowOf, new VirtualListLayout { EstimatedItemHeight = 40f });

        // The view goes over every place twice: the first time measures the rows, the second fills the pools of rows and buffers.
        Scene.RenderFrame();
        for (var i = 0; i < 2 * Places; i++)
            Scroll();

        return list;
    }

    /// <summary>Builds the row of an item.</summary>
    /// <param name="setup">The setup of the row.</param>
    /// <param name="item">The item.</param>
    /// <returns>The row.</returns>
    private static Element RowOf(ComponentSetup setup, VirtualItem<Item> item)
    {
        var box = setup.AddBox(new Rect(0f, 0f, 0f, item.Item.Value.Height), Color.Black);
        ((Element)box).Bind(item.Item, box, static (box, row) => box.Bounds = new Rect(0f, 0f, 0f, row.Height));

        return box;
    }

    /// <summary>The value of an item.</summary>
    /// <param name="Height">The height of its row, in physical pixels.</param>
    private sealed record Item(float Height);
}
