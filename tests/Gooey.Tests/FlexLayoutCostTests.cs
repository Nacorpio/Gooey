using Gooey;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests what a change costs in a tree of nested flex layouts.</summary>
public sealed class FlexLayoutCostTests
{
    /// <summary>
    /// Checks that laying out a nested tree again asks each level only a few times, so nesting never costs a power of the
    /// number of questions a level asks.
    /// </summary>
    /// <param name="wraps">Whether every layout wraps.</param>
    /// <param name="alignment">The alignment of every layout.</param>
    /// <param name="isRigid">Whether the children have a basis and no room to grow, so that they shrink.</param>
    [Test]
    [Arguments(false, LayoutAlignment.Stretch, false)]
    [Arguments(false, LayoutAlignment.Start, false)]
    [Arguments(true, LayoutAlignment.Stretch, false)]
    [Arguments(false, LayoutAlignment.Stretch, true)]
    public async Task Laying_out_a_deep_tree_again_asks_each_level_a_few_times(bool wraps, LayoutAlignment alignment, bool isRigid)
    {
        var shallow = Calls(8, wraps, alignment, isRigid);
        var deep = Calls(16, wraps, alignment, isRigid);

        // Where every child has a basis, the content of each level is also measured in the width its ancestors want it
        // to have, which grows with the square of the depth, but far slower than doubling at each level.
        await Assert.That(shallow).IsLessThanOrEqualTo(8 * (isRigid ? 8 : 5));
        await Assert.That(deep).IsLessThanOrEqualTo(16 * (isRigid ? 10 : 5));
    }

    /// <summary>Helper: counts the calls into the layouts when the Element at the bottom of a nested tree changes size.</summary>
    /// <param name="depth">The number of nested layouts.</param>
    /// <param name="wraps">Whether every layout wraps.</param>
    /// <param name="alignment">The alignment of every layout.</param>
    /// <param name="isRigid">Whether the children have a basis, so that they shrink.</param>
    /// <returns>The number of calls.</returns>
    private static int Calls(int depth, bool wraps, LayoutAlignment alignment, bool isRigid)
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(800, 600));
        var calls = new Counter();
        headless.Window.Layout = new FlexLayout();
        Element parent = headless.Window.AddGroup();
        parent.SetLayoutValue(FlexLayout.Grow, 1f);
        for (var i = 0; i < depth; i++)
        {
            parent.Layout = new CountingLayout(new FlexLayout { Axis = i % 2 == 0 ? LayoutAxis.Horizontal : LayoutAxis.Vertical, Wrap = wraps, Alignment = alignment }, calls);
            parent.AddBox(new Rect(0f, 0f, 7f, 7f), Color.Black);
            var next = parent.AddGroup();
            next.SetLayoutValue(FlexLayout.Grow, 1f);
            if (isRigid)
                next.SetLayoutValue(FlexLayout.Basis, 900f);

            parent = next;
        }

        parent.Layout = new CountingLayout(new FlexLayout { Alignment = alignment }, calls);
        var leaf = parent.AddBox(new Rect(0f, 0f, 5f, 5f), Color.Black);
        headless.RenderFrames();
        calls.Value = 0;

        leaf.Bounds = new Rect(0f, 0f, 9f, 9f);
        headless.RenderFrames();

        return calls.Value;
    }

    /// <summary>A number of calls.</summary>
    private sealed class Counter
    {
        /// <summary>The number.</summary>
        public int Value;
    }

    /// <summary>A flex layout that counts how often it is asked.</summary>
    /// <param name="inner">The flex layout.</param>
    /// <param name="calls">The count.</param>
    private sealed class CountingLayout(FlexLayout inner, Counter calls) : ILayout
    {
        /// <inheritdoc/>
        public LayoutInsets Padding => inner.Padding;

        /// <inheritdoc/>
        public LayoutSize Measure(LayoutChildren children, LayoutConstraints constraints)
        {
            calls.Value++;

            return inner.Measure(children, constraints);
        }

        /// <inheritdoc/>
        public void Arrange(LayoutChildren children, LayoutSize size)
        {
            calls.Value++;
            inner.Arrange(children, size);
        }

        /// <inheritdoc/>
        public float MeasureMinimum(LayoutChildren children, LayoutAxis axis, float across)
        {
            calls.Value++;

            return inner.MeasureMinimum(children, axis, across);
        }
    }
}
