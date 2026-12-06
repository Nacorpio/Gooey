using Gooey;
using Gooey.Rendering;

/// <summary>
/// Tests that a sticky Element is held inside a scrolling Element, or the window, by its offsets, and leaves with the
/// section it is in. The expected positions are what CSS gives the same input with <c>position: sticky</c>.
/// </summary>
public sealed class StickyPositioningTests
{
    /// <summary>The color of the scrolling Element.</summary>
    private static readonly Color _frame = new(0.5f, 0.5f, 0.5f);

    /// <summary>The color of the sections.</summary>
    private static readonly Color _section = new(0.9f, 0.9f, 0.9f);

    /// <summary>The color of the sticky headers.</summary>
    private static readonly Color _header = new(1f, 0f, 0f);

    /// <summary>Checks that a sticky header stays where it is placed until its section scrolls it past the top.</summary>
    [Test]
    public async Task A_sticky_header_stays_at_the_top_of_the_viewport()
    {
        using var scene = new OverflowScene();
        var (list, headers) = Sections(scene, top: 0f);

        var before = Where(scene, headers[0]);
        list.ScrollOffset = new Point(0f, 50f);
        var after = Where(scene, headers[0]);

        await Assert.That((before, after)).IsEqualTo((new Rect(0f, 0f, 100f, 20f), new Rect(0f, 0f, 100f, 20f)));
    }

    /// <summary>Checks that the distance in the offset is kept from the edge of the viewport.</summary>
    [Test]
    public async Task A_sticky_header_keeps_its_distance_from_the_top()
    {
        using var scene = new OverflowScene();
        var (list, headers) = Sections(scene, top: 8f);

        list.ScrollOffset = new Point(0f, 50f);

        await Assert.That(Where(scene, headers[0]).Y).IsEqualTo(8f);
    }

    /// <summary>Checks that a header leaves with the section that holds it, instead of staying over the next section.</summary>
    [Test]
    public async Task A_sticky_header_leaves_with_its_section()
    {
        using var scene = new OverflowScene();
        var (list, headers) = Sections(scene, top: 0f);

        list.ScrollOffset = new Point(0f, 190f);

        // The first section ends at 200 - 190 = 10, so its header, 20 tall, ends there too.
        await Assert.That((Where(scene, headers[0]).Y, Where(scene, headers[1]).Y)).IsEqualTo((-10f, 10f));
    }

    /// <summary>Checks that the next header takes over at the top once the one before has left.</summary>
    [Test]
    public async Task The_next_header_takes_the_top_when_its_section_arrives()
    {
        using var scene = new OverflowScene();
        var (list, headers) = Sections(scene, top: 0f);

        list.ScrollOffset = new Point(0f, 250f);

        // The first section ended at 200 - 250 = -50, and took its header, 20 tall, with it.
        await Assert.That((Where(scene, headers[0]).Y, Where(scene, headers[1]).Y)).IsEqualTo((-70f, 0f));
    }

    /// <summary>Checks that an Element with a bottom offset waits at the bottom edge until its place scrolls into view.</summary>
    [Test]
    public async Task A_sticky_element_with_a_bottom_offset_holds_the_bottom_edge()
    {
        using var scene = new OverflowScene();
        var list = scene.Window.AddBox(new Rect(0f, 0f, 100f, 100f), _frame);
        list.Overflow = Overflow.Scroll;
        var content = list.AddBox(new Rect(0f, 0f, 100f, 400f), _section);
        var footer = content.AddBox(new Rect(0f, 200f, 100f, 20f), _header);
        footer.Positioning = Positioning.Sticky;
        footer.Offsets = new PositionOffsets(Bottom: 0f);

        var held = Where(scene, footer);
        list.ScrollOffset = new Point(0f, 150f);
        var arrived = Where(scene, footer);

        await Assert.That((held.Y, arrived.Y)).IsEqualTo((80f, 50f));
    }

    /// <summary>Checks that start and end offsets are logical: the start edge is the right one in a mirrored flow.</summary>
    [Test]
    public async Task A_start_offset_holds_the_right_edge_of_a_mirrored_element()
    {
        using var scene = new OverflowScene();
        var list = scene.Window.AddBox(new Rect(0f, 0f, 100f, 50f), _frame);
        list.Overflow = Overflow.Scroll;
        list.Layout = new StackLayout { Axis = LayoutAxis.Horizontal };
        list.FlowDirection = FlowDirection.Mirrored;
        var boxes = new Box[5];
        for (var i = 0; i < boxes.Length; i++)
            boxes[i] = list.AddBox(new Rect(0f, 0f, 40f, 50f), i == 2 ? _header : _section);

        boxes[2].Positioning = Positioning.Sticky;
        boxes[2].Offsets = new PositionOffsets(Start: 0f);
        list.ScrollOffset = new Point(100f, 0f);

        // Scrolling would put it at 80, past the right edge of the viewport, which it holds.
        await Assert.That(Where(scene, boxes[2]).X).IsEqualTo(60f);
    }

    /// <summary>Checks that a sticky child of the window is held in the window.</summary>
    [Test]
    public async Task A_sticky_element_without_a_scrolling_ancestor_is_held_in_the_window()
    {
        using var scene = new OverflowScene();
        var banner = scene.Window.AddBox(new Rect(0f, -30f, 100f, 20f), _header);
        banner.Positioning = Positioning.Sticky;
        banner.Offsets = new PositionOffsets(Top: 5f);

        await Assert.That(Where(scene, banner).Y).IsEqualTo(5f);
    }

    /// <summary>Checks that moving a sticky Element does not change where layout put it.</summary>
    [Test]
    public async Task Sticking_does_not_change_the_layout_bounds()
    {
        using var scene = new OverflowScene();
        var (list, headers) = Sections(scene, top: 0f);

        list.ScrollOffset = new Point(0f, 250f);
        scene.RenderFrames();

        await Assert.That(headers[1].LayoutBounds).IsEqualTo(new Rect(0f, 0f, 100f, 20f));
    }

    /// <summary>Checks that holding an Element in view as it scrolls allocates nothing.</summary>
    [Test]
    public async Task A_frame_with_sticky_elements_allocates_nothing()
    {
        using var scene = new OverflowScene();
        var (list, _) = Sections(scene, top: 0f);
        scene.RenderFrames();

        for (var i = 1; i <= 12; i++)
        {
            list.ScrollOffset = new Point(0f, i * 20f);
            scene.RenderFrames();
        }

        var frames = new Gooey.Diagnostics.FrameRecord[16];
        var count = scene.Window.Timeline.CopyRecent(frames);

        await Assert.That(frames.AsSpan(count - 12, 12).ToArray().Sum(static frame => frame.UiAllocatedBytes)).IsEqualTo(0);
    }

    /// <summary>Adds a scrolling Box of 100 by 100 pixels with two sections of 200 pixels, each with a sticky header of 20 pixels.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="top">The distance of the headers from the top of the viewport.</param>
    /// <returns>The scrolling Box, and the headers.</returns>
    private static (Box List, Box[] Headers) Sections(OverflowScene scene, float top)
    {
        var list = scene.Window.AddBox(new Rect(0f, 0f, 100f, 100f), _frame);
        list.Overflow = Overflow.Scroll;
        list.Layout = new StackLayout();
        var headers = new Box[2];
        for (var i = 0; i < headers.Length; i++)
        {
            var section = list.AddBox(new Rect(0f, 0f, 0f, 200f), _section);
            headers[i] = section.AddBox(new Rect(0f, 0f, 100f, 20f), _header);
            headers[i].Positioning = Positioning.Sticky;
            headers[i].Offsets = new PositionOffsets(Top: top);
            section.AddBox(new Rect(0f, 20f, 100f, 180f), _section);
        }

        return (list, headers);
    }

    /// <summary>Gets where an Element is drawn, which the draw list and the window position of the Element must agree on.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="element">The Element, a header or a sticky Box.</param>
    /// <returns>Its rectangle within the window.</returns>
    private static Rect Where(OverflowScene scene, Box element)
    {
        var position = element.WindowPosition;
        scene.RenderFrames();
        var drawn = scene.Gpu.LastFrame.Quads.ToArray().Where(quad => quad.Color.Equals(_header)).Select(static quad => quad.Bounds)
            .Where(bounds => bounds.X == position.X && bounds.Y == position.Y).ToArray();
        if (drawn.Length != 1)
            throw new InvalidOperationException($"The draw list has {drawn.Length} header quads at {position}, which WindowPosition says the Element is at.");

        return drawn[0];
    }
}
