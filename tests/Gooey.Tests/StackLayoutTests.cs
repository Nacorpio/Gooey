using Gooey;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that a stack layout places children one after another along one axis.</summary>
public sealed class StackLayoutTests
{
    /// <summary>The size of the windows of these tests.</summary>
    private static readonly PixelSize _size = new(800, 600);

    /// <summary>Checks that a vertical stack places children below each other, with the gap between them, each as wide as the stack.</summary>
    [Test]
    public async Task A_vertical_stack_places_children_below_each_other_and_stretches_them()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, _size);
        var panel = headless.Window.AddBox(new Rect(10f, 20f, 200f, 300f), Color.White);
        panel.Layout = new StackLayout { Gap = 4f };

        panel.AddBox(new Rect(50f, 50f, 0f, 30f), Color.Black);
        panel.AddBox(new Rect(0f, 0f, 60f, 20f), Color.Black);
        headless.RenderFrames();

        await Assert.That(Quads(gpu.LastFrame)).IsEqualTo(Format(new Rect(10f, 20f, 200f, 300f), new Rect(10f, 20f, 200f, 30f), new Rect(10f, 54f, 60f, 20f)));
    }

    /// <summary>Checks that a horizontal stack places children from its start on, each placed across the stack as its alignment says.</summary>
    /// <param name="alignment">The alignment.</param>
    /// <param name="firstTop">Where the first child, 10 high in a stack 41 high, goes.</param>
    /// <param name="firstHeight">How high it is.</param>
    [Test]
    [Arguments(LayoutAlignment.Stretch, 0f, 10f)]
    [Arguments(LayoutAlignment.Start, 0f, 10f)]
    [Arguments(LayoutAlignment.Center, 15f, 10f)]
    [Arguments(LayoutAlignment.End, 31f, 10f)]
    public async Task A_horizontal_stack_aligns_children_across_it(LayoutAlignment alignment, float firstTop, float firstHeight)
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, _size);
        var bar = headless.Window.AddBox(new Rect(0f, 0f, 200f, 41f), Color.White);
        bar.Layout = new StackLayout { Axis = LayoutAxis.Horizontal, Gap = 5f, Alignment = alignment };

        bar.AddBox(new Rect(0f, 0f, 30f, 10f), Color.Black);
        bar.AddBox(new Rect(0f, 0f, 20f, 0f), Color.Black);
        headless.RenderFrames();

        var secondHeight = alignment == LayoutAlignment.Stretch ? 41f : 0f;
        var secondTop = alignment switch { LayoutAlignment.Center => 20f, LayoutAlignment.End => 41f, _ => 0f };
        await Assert.That(Quads(gpu.LastFrame)).IsEqualTo(Format(new Rect(0f, 0f, 200f, 41f), new Rect(0f, firstTop, 30f, firstHeight), new Rect(35f, secondTop, 20f, secondHeight)));
    }

    /// <summary>Checks that a stack with no size of its own is as long as its children and gaps, and as wide as the widest child.</summary>
    [Test]
    public async Task A_stack_wants_the_sum_of_its_children_along_its_axis_and_the_largest_across_it()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var group = headless.Window.AddGroup();
        group.Layout = new StackLayout { Gap = 3f };
        group.AddBox(new Rect(0f, 0f, 30f, 10f), Color.Black);
        group.AddBox(new Rect(0f, 0f, 70f, 20f), Color.Black);
        var stretched = group.AddBox(new Rect(0f, 0f, 0f, 5f), Color.Black);

        var wanted = group.LayoutBounds;

        await Assert.That(wanted).IsEqualTo(new Rect(0f, 0f, 70f, 41f));
        await Assert.That(stretched.LayoutBounds).IsEqualTo(new Rect(0f, 36f, 70f, 5f));
    }

    /// <summary>Checks that a gap that is negative or not a number is refused.</summary>
    /// <param name="gap">The gap.</param>
    [Test]
    [Arguments(-1f)]
    [Arguments(float.NaN)]
    [Arguments(float.PositiveInfinity)]
    public async Task A_gap_that_is_no_extent_is_refused(float gap) =>
        await Assert.That(() => new StackLayout { Gap = gap }).Throws<ArgumentOutOfRangeException>();

    /// <summary>Helper: writes the quads of a frame as text, in draw order.</summary>
    /// <param name="frame">The frame.</param>
    /// <returns>The rectangles.</returns>
    private static string Quads(FramePacket frame) => Format([.. frame.Quads.ToArray().Select(static quad => quad.Bounds)]);

    /// <summary>Helper: writes rectangles as text, in the order given.</summary>
    /// <param name="rectangles">The rectangles.</param>
    /// <returns>The text.</returns>
    private static string Format(params Rect[] rectangles) => string.Join("; ", rectangles);
}
