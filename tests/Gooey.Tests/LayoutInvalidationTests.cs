using Gooey;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that a change lays out only what it affects.</summary>
public sealed class LayoutInvalidationTests
{
    /// <summary>The size of the windows of these tests.</summary>
    private static readonly PixelSize _size = new(800, 600);

    /// <summary>Checks that a change in one subtree neither measures nor arranges the subtree beside it.</summary>
    [Test]
    public async Task An_unchanged_subtree_under_unchanged_constraints_is_not_measured_again()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, _size);
        var panel = headless.Window.AddBox(new Rect(0f, 0f, 200f, 400f), Color.White);
        panel.Layout = new StackLayout();
        var first = new CountingLayout();
        var second = new CountingLayout();
        var changing = panel.AddGroup();
        changing.Layout = first;
        var row = changing.AddBox(new Rect(0f, 0f, 0f, 10f), Color.Black);
        var still = panel.AddGroup();
        still.Layout = second;
        still.AddBox(new Rect(0f, 0f, 0f, 20f), Color.Black);
        headless.RenderFrames();
        var (changedMeasures, stillMeasures, stillArranges) = (first.Measures, second.Measures, second.Arranges);

        row.Bounds = new Rect(0f, 0f, 0f, 30f);
        headless.RenderFrames();

        await Assert.That(first.Measures).IsGreaterThan(changedMeasures);
        await Assert.That(second.Measures).IsEqualTo(stillMeasures);
        await Assert.That(second.Arranges).IsEqualTo(stillArranges);
        await Assert.That(gpu.LastFrame.Quads.Span[2].Bounds).IsEqualTo(new Rect(0f, 30f, 200f, 20f));
    }

    /// <summary>A vertical stack that counts how often it is asked.</summary>
    private sealed class CountingLayout : ILayout
    {
        /// <summary>The stack that does the work.</summary>
        private readonly StackLayout _stack = new();

        /// <summary>Gets the number of times <see cref="Measure"/> ran.</summary>
        public int Measures { get; private set; }

        /// <summary>Gets the number of times <see cref="Arrange"/> ran.</summary>
        public int Arranges { get; private set; }

        /// <inheritdoc/>
        public LayoutSize Measure(LayoutChildren children, LayoutConstraints constraints)
        {
            Measures++;

            return _stack.Measure(children, constraints);
        }

        /// <inheritdoc/>
        public void Arrange(LayoutChildren children, LayoutSize size)
        {
            Arranges++;
            _stack.Arrange(children, size);
        }
    }
}
