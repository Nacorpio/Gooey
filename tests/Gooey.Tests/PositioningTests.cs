using Gooey.Platform;
using Gooey;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>
/// Tests relative, absolute and fixed positioning and the stacking order. The expected rectangles are what CSS gives the
/// same input with <c>position</c>, logical <c>inset</c> values and <c>z-index</c>.
/// </summary>
public sealed class PositioningTests
{
    /// <summary>Checks that a relative Element moves by its offsets while its siblings stay where they were.</summary>
    [Test]
    public async Task A_relative_element_moves_by_its_offsets_and_leaves_its_siblings_in_place()
    {
        using var scene = new Scene();
        var row = scene.Row(200f, 50f);
        var first = row.AddBox(new Rect(0f, 0f, 30f, 20f), Color.Black);
        var second = row.AddBox(new Rect(0f, 0f, 30f, 20f), Color.Black);

        first.Positioning = Positioning.Relative;
        first.Offsets = new PositionOffsets(Start: 10f, Top: 5f);
        scene.RenderFrames();

        await Assert.That((first.LayoutBounds, second.LayoutBounds)).IsEqualTo((new Rect(10f, 5f, 30f, 20f), new Rect(30f, 0f, 30f, 20f)));
    }

    /// <summary>Checks that an end offset moves a relative Element toward the start, and that a start offset wins over it.</summary>
    [Test]
    public async Task A_relative_end_offset_moves_toward_the_start_and_start_wins()
    {
        using var scene = new Scene();
        var row = scene.Row(200f, 50f);
        var end = row.AddBox(new Rect(0f, 0f, 30f, 20f), Color.Black);
        var both = row.AddBox(new Rect(0f, 0f, 30f, 20f), Color.Black);
        end.Positioning = Positioning.Relative;
        both.Positioning = Positioning.Relative;

        end.Offsets = new PositionOffsets(End: 7f, Bottom: 3f);
        both.Offsets = new PositionOffsets(Start: 4f, End: 40f);
        scene.RenderFrames();

        await Assert.That((end.LayoutBounds, both.LayoutBounds)).IsEqualTo((new Rect(-7f, -3f, 30f, 20f), new Rect(34f, 0f, 30f, 20f)));
    }

    /// <summary>Checks that an absolute Element takes no room in the layout of its parent.</summary>
    [Test]
    public async Task An_absolute_element_takes_no_room_in_its_parents_layout()
    {
        using var scene = new Scene();
        var row = scene.Row(200f, 50f);
        var first = row.AddBox(new Rect(0f, 0f, 30f, 20f), Color.Black);
        var floating = row.AddBox(new Rect(0f, 0f, 40f, 10f), Color.Black);
        var last = row.AddBox(new Rect(0f, 0f, 30f, 20f), Color.Black);

        floating.Positioning = Positioning.Absolute;
        scene.RenderFrames();

        await Assert.That((first.LayoutBounds, last.LayoutBounds)).IsEqualTo((new Rect(0f, 0f, 30f, 20f), new Rect(30f, 0f, 30f, 20f)));
    }

    /// <summary>Checks that an absolute Element is placed by its offsets within its nearest positioned ancestor.</summary>
    [Test]
    public async Task An_absolute_element_is_placed_within_its_nearest_positioned_ancestor()
    {
        using var scene = new Scene();
        var outer = scene.Window.AddBox(new Rect(20f, 30f, 200f, 100f), Color.White);
        outer.Positioning = Positioning.Relative;
        var plain = outer.AddBox(new Rect(10f, 10f, 100f, 60f), Color.White);
        var child = plain.AddBox(new Rect(0f, 0f, 20f, 10f), Color.Black);

        child.Positioning = Positioning.Absolute;
        child.Offsets = new PositionOffsets(Start: 15f, Top: 8f);
        scene.RenderFrames();

        await Assert.That(child.WindowPosition).IsEqualTo(new Point(35f, 38f));
    }

    /// <summary>Checks that an absolute Element with both offsets of an axis and no size of its own fills what they leave.</summary>
    [Test]
    public async Task An_absolute_element_with_both_offsets_fills_what_they_leave()
    {
        using var scene = new Scene();
        var outer = scene.Window.AddBox(new Rect(0f, 0f, 200f, 100f), Color.White);
        outer.Positioning = Positioning.Relative;
        var child = outer.AddBox(new Rect(0f, 0f, 0f, 0f), Color.Black);

        child.Positioning = Positioning.Absolute;
        child.Offsets = new PositionOffsets(Start: 10f, Top: 5f, End: 20f, Bottom: 15f);
        scene.RenderFrames();

        await Assert.That(child.LayoutBounds).IsEqualTo(new Rect(10f, 5f, 170f, 80f));
    }

    /// <summary>Checks that offsets are logical: a mirrored reference measures a start offset from the right edge.</summary>
    [Test]
    public async Task Offsets_are_measured_from_the_start_of_a_mirrored_reference()
    {
        using var scene = new Scene();
        var outer = scene.Window.AddBox(new Rect(0f, 0f, 200f, 100f), Color.White);
        outer.Positioning = Positioning.Relative;
        outer.FlowDirection = FlowDirection.Mirrored;
        var child = outer.AddBox(new Rect(0f, 0f, 30f, 10f), Color.Black);

        child.Positioning = Positioning.Absolute;
        child.Offsets = new PositionOffsets(Start: 12f, Top: 4f);
        scene.RenderFrames();

        await Assert.That(child.LayoutBounds).IsEqualTo(new Rect(158f, 4f, 30f, 10f));
    }

    /// <summary>Checks that a fixed Element is placed within the window, whatever its ancestors do.</summary>
    [Test]
    public async Task A_fixed_element_is_placed_within_the_window()
    {
        using var scene = new Scene();
        var outer = scene.Window.AddBox(new Rect(50f, 60f, 100f, 100f), Color.White);
        outer.Positioning = Positioning.Relative;
        var child = outer.AddBox(new Rect(0f, 0f, 20f, 10f), Color.Black);

        child.Positioning = Positioning.Fixed;
        child.Offsets = new PositionOffsets(Start: 5f, Top: 6f);
        scene.RenderFrames();

        await Assert.That(child.WindowPosition).IsEqualTo(new Point(5f, 6f));
    }

    /// <summary>Checks that positioned Elements are drawn after those that are not, in tree order.</summary>
    [Test]
    public async Task Positioned_elements_are_drawn_over_the_others_in_tree_order()
    {
        using var scene = new Scene();
        var first = scene.Window.AddBox(new Rect(0f, 0f, 10f, 10f), _red);
        var second = scene.Window.AddBox(new Rect(0f, 0f, 10f, 10f), _green);
        scene.Window.AddBox(new Rect(0f, 0f, 10f, 10f), _blue);

        first.Positioning = Positioning.Relative;
        second.Positioning = Positioning.Relative;
        scene.RenderFrames();

        await Assert.That(scene.Order()).IsEqualTo("B R G");
    }

    /// <summary>Checks that a z-index orders layers among siblings, and that equal ones follow tree order.</summary>
    [Test]
    public async Task A_z_index_orders_siblings_and_ties_follow_tree_order()
    {
        using var scene = new Scene();
        var red = scene.Window.AddBox(new Rect(0f, 0f, 10f, 10f), _red);
        var green = scene.Window.AddBox(new Rect(0f, 0f, 10f, 10f), _green);
        var blue = scene.Window.AddBox(new Rect(0f, 0f, 10f, 10f), _blue);
        red.Positioning = green.Positioning = blue.Positioning = Positioning.Relative;

        red.ZIndex = 2;
        green.ZIndex = 1;
        blue.ZIndex = 1;
        scene.RenderFrames();

        await Assert.That(scene.Order()).IsEqualTo("G B R");
    }

    /// <summary>Checks that a positioned Element without a z-index lets its descendants take part in the stacking order of the ancestor context, as CSS does.</summary>
    [Test]
    public async Task A_z_index_orders_layers_across_subtrees()
    {
        using var scene = new Scene();
        var low = scene.Window.AddBox(new Rect(0f, 0f, 10f, 10f), _red);
        var host = scene.Window.AddBox(new Rect(0f, 0f, 10f, 10f), _green);
        var high = host.AddBox(new Rect(0f, 0f, 10f, 10f), _blue);
        low.Positioning = host.Positioning = high.Positioning = Positioning.Relative;

        low.ZIndex = 1;
        high.ZIndex = 5;
        scene.RenderFrames();

        await Assert.That(scene.Order()).IsEqualTo("G R B");
    }

    /// <summary>Checks that a z-index on a positioned Element starts a stacking context that keeps its descendants together.</summary>
    [Test]
    public async Task A_z_index_starts_a_stacking_context_for_the_subtree()
    {
        using var scene = new Scene();
        var host = scene.Window.AddBox(new Rect(0f, 0f, 10f, 10f), _green);
        var inner = host.AddBox(new Rect(0f, 0f, 10f, 10f), _blue);
        var other = scene.Window.AddBox(new Rect(0f, 0f, 10f, 10f), _red);
        host.Positioning = inner.Positioning = other.Positioning = Positioning.Relative;

        host.ZIndex = 1;
        inner.ZIndex = 100;
        other.ZIndex = 2;
        scene.RenderFrames();

        await Assert.That(scene.Order()).IsEqualTo("G B R");
    }

    /// <summary>Checks that a negative z-index is drawn behind the Elements without one.</summary>
    [Test]
    public async Task A_negative_z_index_is_drawn_behind_the_others()
    {
        using var scene = new Scene();
        var back = scene.Window.AddBox(new Rect(0f, 0f, 10f, 10f), _red);
        scene.Window.AddBox(new Rect(0f, 0f, 10f, 10f), _green);
        back.Positioning = Positioning.Relative;

        back.ZIndex = -1;
        scene.RenderFrames();

        await Assert.That(scene.Order()).IsEqualTo("R G");
    }

    /// <summary>Checks that going back to static positioning puts an Element back in the flow where it was.</summary>
    [Test]
    public async Task Going_back_to_static_puts_the_element_back_in_the_flow()
    {
        using var scene = new Scene();
        var row = scene.Row(200f, 50f);
        var first = row.AddBox(new Rect(0f, 0f, 30f, 20f), Color.Black);
        var second = row.AddBox(new Rect(0f, 0f, 30f, 20f), Color.Black);
        first.Positioning = Positioning.Absolute;
        scene.RenderFrames();

        first.Positioning = Positioning.Static;
        scene.RenderFrames();

        await Assert.That((first.LayoutBounds, second.LayoutBounds)).IsEqualTo((new Rect(0f, 0f, 30f, 20f), new Rect(30f, 0f, 30f, 20f)));
    }

    /// <summary>Checks that an offset that changes nothing, or applies to a static Element, presents no frame.</summary>
    [Test]
    public async Task Offsets_that_move_nothing_present_no_frame()
    {
        using var scene = new Scene();
        var box = scene.Window.AddBox(new Rect(0f, 0f, 10f, 10f), Color.Black);
        scene.RenderFrames();
        var before = scene.Window.Timeline.FramesPresented;

        box.Offsets = new PositionOffsets(Start: 5f);
        box.Offsets = new PositionOffsets(Start: 5f);
        box.ZIndex = null;
        scene.RenderFrames();

        await Assert.That(scene.Window.Timeline.FramesPresented).IsEqualTo(before);
    }

    /// <summary>Checks that infinite offsets and undefined positionings are refused.</summary>
    [Test]
    public async Task Offsets_that_are_not_finite_and_undefined_positionings_throw()
    {
        using var scene = new Scene();
        var box = scene.Window.AddBox(new Rect(0f, 0f, 10f, 10f), Color.Black);

        await Assert.That(() => box.Offsets = new PositionOffsets(Start: float.NaN)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => box.Offsets = new PositionOffsets(Top: float.PositiveInfinity)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => box.Positioning = (Positioning)99).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Checks that frames allocate nothing once Elements are positioned and their offsets and stacking change every frame.</summary>
    [Test]
    public async Task Frames_with_positioned_elements_allocate_nothing_once_warm()
    {
        using var scene = new Scene();
        var host = scene.Window.AddBox(new Rect(0f, 0f, 200f, 200f), Color.White);
        host.Positioning = Positioning.Relative;
        var children = new Box[20];
        for (var i = 0; i < 20; i++)
        {
            var child = host.AddBox(new Rect(0f, 0f, 10f, 10f), Color.Black);
            child.Positioning = i % 2 == 0 ? Positioning.Absolute : Positioning.Relative;
            child.ZIndex = i % 5;
            children[i] = child;
        }

        for (var i = 0; i < 10; i++)
        {
            children[i].Offsets = new PositionOffsets(Start: i, Top: i);
            children[i + 10].ZIndex = i;
            scene.RenderFrames();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 20; i++)
        {
            children[i % 10].Offsets = new PositionOffsets(Start: 20 + i, Top: 3f);
            children[10 + i % 10].ZIndex = 30 + i;
            scene.RenderFrames();
        }

        await Assert.That(GC.GetAllocatedBytesForCurrentThread() - before).IsLessThan(1024);
    }

    /// <summary>The color of the first Box.</summary>
    private static readonly Color _red = new(1f, 0f, 0f);

    /// <summary>The color of the second Box.</summary>
    private static readonly Color _green = new(0f, 1f, 0f);

    /// <summary>The color of the third Box.</summary>
    private static readonly Color _blue = new(0f, 0f, 1f);

    /// <summary>A decoder for platforms without one, which these tests do not need.</summary>
    private sealed class NoPictures : IPictureDecoder
    {
        /// <inheritdoc/>
        public Picture Decode(ReadOnlySpan<byte> encoded) => throw new NotSupportedException("These tests decode no pictures.");
    }

    /// <summary>A window over a recording backend and fake fonts.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>The platform of the window.</summary>
        private readonly HeadlessPlatform _platform;

        /// <summary>Opens a window of 400 by 400 pixels.</summary>
        public Scene()
        {
            _platform = new HeadlessPlatform { Fonts = new FakeFontSystem(), PictureDecoder = new NoPictures() };
            Window = new Window(_platform, Gpu, new WindowOptions("Positioning", new PixelSize(400, 400)));
        }

        /// <summary>Gets the recording backend.</summary>
        public RecordingGpuBackend Gpu { get; } = new();

        /// <summary>Gets the window.</summary>
        public Window Window { get; }

        /// <summary>Adds a Box at the top-left corner of the window that places its children in a row at their own size.</summary>
        /// <param name="width">The width, in physical pixels.</param>
        /// <param name="height">The height, in physical pixels.</param>
        /// <returns>The Box.</returns>
        public Box Row(float width, float height)
        {
            var box = Window.AddBox(new Rect(0f, 0f, width, height), Color.White);
            box.Layout = new FlexLayout { Alignment = LayoutAlignment.Start };

            return box;
        }

        /// <summary>Runs the requested frame and waits until it is presented.</summary>
        public void RenderFrames()
        {
            _platform.RunPendingFrames();
            Window.Flush();
        }

        /// <summary>Names the colors of the last draw list in the order they are drawn, red, green and blue as R, G and B.</summary>
        /// <returns>The names, separated by spaces, without the Boxes of other colors.</returns>
        public string Order() => string.Join(' ', Gpu.LastFrame.Quads.Span.ToArray()
            .Select(static quad => quad.Color.Equals(_red) ? "R" : quad.Color.Equals(_green) ? "G" : quad.Color.Equals(_blue) ? "B" : "")
            .Where(static name => name.Length > 0));

        /// <inheritdoc/>
        public void Dispose() => Window.Dispose();
    }
}
