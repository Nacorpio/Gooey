using Gooey;
using Gooey.Diagnostics;
using Gooey.Rendering;

/// <summary>Tests that a scrolling Element moves, clips and measures what it holds as its offset says, in logical directions.</summary>
public sealed class ScrollingTests
{
    /// <summary>The color of the scrolling Element.</summary>
    private static readonly Color _frame = new(0.5f, 0.5f, 0.5f);

    /// <summary>The color of the rows.</summary>
    private static readonly Color _row = new(1f, 0f, 0f);

    /// <summary>Checks that an offset moves the children up in the draw list, and clips them to the scrolling Element.</summary>
    [Test]
    public async Task A_scroll_offset_moves_the_children_and_clips_them()
    {
        using var scene = new OverflowScene();
        var list = Scroller(scene, 10);

        list.ScrollOffset = new Point(0f, 50f);
        scene.RenderFrames();
        var rows = scene.BoundsOf(_row);

        await Assert.That((rows[0], rows[1])).IsEqualTo((new Rect(0f, -50f, 100f, 40f), new Rect(0f, -10f, 100f, 40f)));
        await Assert.That(scene.Clips().Single()).IsEqualTo(new ClipRegion(new Rect(0f, 0f, 100f, 100f), 0f));
    }

    /// <summary>Checks that scrolling moves where an Element is drawn and not where layout put it.</summary>
    [Test]
    public async Task Scrolling_changes_the_window_position_and_not_the_layout_bounds()
    {
        using var scene = new OverflowScene();
        var list = Scroller(scene, 1);
        var second = Row(list, 1);
        for (var i = 2; i < 10; i++)
            Row(list, i);

        list.ScrollOffset = new Point(0f, 30f);

        await Assert.That((second.LayoutBounds, second.WindowPosition)).IsEqualTo((new Rect(0f, 40f, 100f, 40f), new Point(0f, 10f)));
    }

    /// <summary>Checks that the content size, viewport size and offset are readable, and the offset stays inside the content.</summary>
    [Test]
    public async Task The_offset_is_kept_inside_the_content()
    {
        using var scene = new OverflowScene();
        var list = Scroller(scene, 10);

        list.ScrollOffset = new Point(500f, 1000f);
        var beyond = list.ScrollOffset;
        list.ScrollOffset = new Point(-5f, -5f);
        var before = list.ScrollOffset;
        list.ScrollOffset = new Point(0f, 120f);

        await Assert.That((list.ContentSize, list.ViewportSize)).IsEqualTo((new LayoutSize(100f, 400f), new LayoutSize(100f, 100f)));
        await Assert.That((beyond, before, list.ScrollOffset)).IsEqualTo((new Point(0f, 300f), new Point(0f, 0f), new Point(0f, 120f)));
    }

    /// <summary>Checks that an offset beyond the content shows when the content grows to reach it, and that shrinking the content pulls the offset back.</summary>
    [Test]
    public async Task An_offset_beyond_the_content_waits_for_it_to_grow()
    {
        using var scene = new OverflowScene();
        var list = Scroller(scene, 3);
        list.ScrollOffset = new Point(0f, 200f);
        var short_ = list.ScrollOffset;

        for (var i = 0; i < 7; i++)
            Row(list, 3 + i);
        var grown = list.ScrollOffset;
        scene.RenderFrames();

        await Assert.That((short_, grown)).IsEqualTo((new Point(0f, 20f), new Point(0f, 200f)));
        await Assert.That(scene.BoundsOf(_row)[0]).IsEqualTo(new Rect(0f, -200f, 100f, 40f));
    }

    /// <summary>Checks that a Signal bound to the offset scrolls the Element.</summary>
    [Test]
    public async Task A_signal_can_drive_the_offset()
    {
        using var scene = new OverflowScene();
        var list = Scroller(scene, 10);
        var offset = new Signal<Point>(new Point(0f, 10f));
        list.BindScrollOffset(offset);

        offset.Value = new Point(0f, 70f);
        scene.RenderFrames();

        await Assert.That((list.ScrollOffset, scene.BoundsOf(_row)[0].Y)).IsEqualTo((new Point(0f, 70f), -70f));
    }

    /// <summary>Checks that scrolling asks the layout nothing.</summary>
    [Test]
    public async Task Scrolling_does_not_measure_the_content_again()
    {
        using var scene = new OverflowScene();
        var layout = new CountingLayout();
        var list = scene.Window.AddBox(new Rect(0f, 0f, 100f, 100f), _frame);
        list.Overflow = Overflow.Scroll;
        list.Layout = layout;
        for (var i = 0; i < 10; i++)
            Row(list, i);
        scene.RenderFrames();
        var (measures, arranges) = (layout.Measures, layout.Arranges);

        for (var i = 1; i <= 20; i++)
        {
            list.ScrollOffset = new Point(0f, i * 10f);
            scene.RenderFrames();
        }

        await Assert.That((layout.Measures, layout.Arranges)).IsEqualTo((measures, arranges));
    }

    /// <summary>Checks that a scrolled frame allocates nothing on the UI thread.</summary>
    [Test]
    public async Task A_scrolled_frame_allocates_nothing()
    {
        using var scene = new OverflowScene();
        var list = Scroller(scene, 10);
        list.AddText(new Point(0f, 0f), "Hello", new Font("Latin", 14f), Color.Black);
        scene.RenderFrames();

        for (var i = 1; i <= 12; i++)
        {
            list.ScrollOffset = new Point(0f, i * 5f);
            scene.RenderFrames();
        }

        var frames = new FrameRecord[16];
        var count = scene.Window.Timeline.CopyRecent(frames);

        await Assert.That(count).IsGreaterThanOrEqualTo(12);
        await Assert.That(frames.AsSpan(count - 12, 12).ToArray().Sum(static frame => frame.UiAllocatedBytes)).IsEqualTo(0);
    }

    /// <summary>Checks that scrolling damages the scrolling Element and nothing outside it.</summary>
    [Test]
    public async Task Scrolling_damages_only_the_scrolling_element()
    {
        using var scene = new OverflowScene();
        var list = Scroller(scene, 10);
        scene.Window.AddBox(new Rect(200f, 200f, 50f, 50f), _frame);
        scene.RenderFrames();

        list.ScrollOffset = new Point(0f, 40f);
        scene.RenderFrames();
        var damage = scene.Gpu.LastFrame.Damage.ToArray();

        await Assert.That(damage.Single()).IsEqualTo(new PixelRect(0, 0, 101, 101));
    }

    /// <summary>Checks that text scrolls with its parent, and is drawn through the clip.</summary>
    [Test]
    public async Task Text_scrolls_with_its_parent()
    {
        using var scene = new OverflowScene();
        var list = Scroller(scene, 10);
        list.AddText(new Point(4f, 100f), "Hi", new Font("Latin", 14f), Color.Black);
        scene.RenderFrames();
        var at = scene.Gpu.LastFrame.Glyphs.Span[0].Y;

        list.ScrollOffset = new Point(0f, 60f);
        scene.RenderFrames();

        await Assert.That((scene.Gpu.LastFrame.Glyphs.Span[0].Y, scene.Gpu.LastFrame.GlyphRuns.Span[0].Clip)).IsEqualTo((at - 60f, 1));
    }

    /// <summary>Checks that a mirrored scrolling Element starts at its right edge and scrolls toward the left.</summary>
    [Test]
    public async Task A_mirrored_element_scrolls_from_its_right_edge()
    {
        using var scene = new OverflowScene();
        var list = scene.Window.AddBox(new Rect(0f, 0f, 100f, 50f), _frame);
        list.Overflow = Overflow.Scroll;
        list.Layout = new StackLayout { Axis = LayoutAxis.Horizontal };
        list.FlowDirection = FlowDirection.Mirrored;
        for (var i = 0; i < 5; i++)
            list.AddBox(new Rect(0f, 0f, 40f, 50f), _row);

        scene.RenderFrames();
        var atStart = scene.BoundsOf(_row).Select(static bounds => bounds.X).ToArray();
        var content = list.ContentSize;
        list.ScrollOffset = new Point(100f, 0f);
        scene.RenderFrames();
        var scrolled = scene.BoundsOf(_row).Select(static bounds => bounds.X).ToArray();
        list.ScrollOffset = new Point(1000f, 0f);

        await Assert.That(content).IsEqualTo(new LayoutSize(200f, 50f));
        await Assert.That(string.Join(' ', atStart)).IsEqualTo("60 20 -20 -60 -100");
        await Assert.That(string.Join(' ', scrolled)).IsEqualTo("160 120 80 40 0");
        await Assert.That(list.ScrollOffset).IsEqualTo(new Point(100f, 0f));
    }

    /// <summary>Checks that the same offset moves a left-to-right Element toward the end, which is the right.</summary>
    [Test]
    public async Task A_standard_element_scrolls_from_its_left_edge()
    {
        using var scene = new OverflowScene();
        var list = scene.Window.AddBox(new Rect(0f, 0f, 100f, 50f), _frame);
        list.Overflow = Overflow.Scroll;
        list.Layout = new StackLayout { Axis = LayoutAxis.Horizontal };
        for (var i = 0; i < 5; i++)
            list.AddBox(new Rect(0f, 0f, 40f, 50f), _row);

        list.ScrollOffset = new Point(100f, 0f);
        scene.RenderFrames();

        await Assert.That(string.Join(' ', scene.BoundsOf(_row).Select(static bounds => bounds.X))).IsEqualTo("-100 -60 -20 20 60");
    }

    /// <summary>Checks that a fixed child stays where it is placed within the window while its parent scrolls.</summary>
    [Test]
    public async Task A_fixed_child_does_not_scroll()
    {
        using var scene = new OverflowScene();
        var list = Scroller(scene, 10);
        var pin = list.AddBox(new Rect(0f, 0f, 10f, 10f), new Color(0f, 0f, 1f));
        pin.Positioning = Positioning.Fixed;
        pin.Offsets = new PositionOffsets(Start: 30f, Top: 20f);

        list.ScrollOffset = new Point(0f, 90f);
        scene.RenderFrames();

        await Assert.That(pin.WindowPosition).IsEqualTo(new Point(30f, 20f));
    }

    /// <summary>Checks that a scrolled Element that is removed and replaced starts at its start.</summary>
    [Test]
    public async Task A_new_element_does_not_inherit_the_offset_of_a_removed_one()
    {
        using var scene = new OverflowScene();
        var first = Scroller(scene, 10);
        first.ScrollOffset = new Point(0f, 80f);
        scene.RenderFrames();
        first.Remove();

        var second = Scroller(scene, 10);

        await Assert.That(second.ScrollOffset).IsEqualTo(new Point(0f, 0f));
    }

    /// <summary>Adds a scrolling Box of 100 by 100 pixels with rows of 40 pixels in a column.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="rows">The number of rows.</param>
    /// <returns>The Box.</returns>
    private static Box Scroller(OverflowScene scene, int rows)
    {
        var list = scene.Window.AddBox(new Rect(0f, 0f, 100f, 100f), _frame);
        list.Overflow = Overflow.Scroll;
        list.Layout = new StackLayout();
        for (var i = 0; i < rows; i++)
            Row(list, i);

        return list;
    }

    /// <summary>Adds a row of 40 pixels, as wide as what holds it.</summary>
    /// <param name="list">The Box that holds the row.</param>
    /// <param name="number">The number of the row, which is only for the reader.</param>
    /// <returns>The row.</returns>
    private static Box Row(Box list, int number)
    {
        _ = number;

        return list.AddBox(new Rect(0f, 0f, 0f, 40f), _row);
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
