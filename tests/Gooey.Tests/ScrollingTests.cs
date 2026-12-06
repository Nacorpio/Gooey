using Gooey;
using Gooey.Platform;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>
/// Tests clipping, scrolling and sticky positioning. The expected values are what CSS gives the same input with
/// <c>overflow</c>, <c>position: sticky</c> and logical offsets.
/// </summary>
public sealed class ScrollingTests
{
    /// <summary>Checks that an Element that clips gives its subtree a clip of its rectangle, and is not clipped by it.</summary>
    [Test]
    public async Task An_element_that_clips_gives_its_subtree_a_clip_of_its_rectangle()
    {
        using var scene = new Scene();
        var box = scene.Window.AddBox(new Rect(10f, 20f, 100f, 50f), Color.White);
        box.Overflow = Overflow.Clip;
        box.AddBox(new Rect(0f, 0f, 300f, 300f), Color.Black);

        scene.RenderFrames();

        var rectangle = new Rect(10f, 20f, 100f, 50f);
        await Assert.That(scene.Frame.Clips.Span[1].Bounds).IsEqualTo(rectangle);
        await Assert.That(scene.Frame.Clips.Length).IsEqualTo(2);
        await Assert.That((scene.Frame.Quads.Span[0].ClipIndex, scene.Frame.Quads.Span[1].ClipIndex)).IsEqualTo((0, 1));
    }

    /// <summary>Checks that a Box clips to its rounded corners.</summary>
    [Test]
    public async Task A_box_clips_to_its_rounded_corners()
    {
        using var scene = new Scene();
        var box = scene.Window.AddBox(new Rect(10f, 20f, 100f, 50f), Color.White, 12f);
        box.Overflow = Overflow.Clip;
        box.AddBox(new Rect(0f, 0f, 300f, 300f), Color.Black);

        scene.RenderFrames();

        await Assert.That(scene.Frame.Clips.Span[1]).IsEqualTo(new ClipRegion(new Rect(10f, 20f, 100f, 50f), new Rect(10f, 20f, 100f, 50f), 12f));
    }

    /// <summary>Checks that nested clips cut each other, and that text and Elements below both name the inner one.</summary>
    [Test]
    public async Task Nested_clips_intersect()
    {
        using var scene = new Scene();
        var outer = scene.Window.AddBox(new Rect(0f, 0f, 100f, 100f), Color.White);
        outer.Overflow = Overflow.Clip;
        var inner = outer.AddBox(new Rect(50f, 50f, 100f, 100f), Color.White);
        inner.Overflow = Overflow.Clip;
        inner.AddBox(new Rect(0f, 0f, 500f, 500f), Color.Black);

        scene.RenderFrames();

        await Assert.That(scene.Frame.Clips.Span[2].Bounds).IsEqualTo(new Rect(50f, 50f, 50f, 50f));
        await Assert.That(scene.Frame.Quads.Span[2].ClipIndex).IsEqualTo(2);
    }

    /// <summary>Checks that a window with no clipping Element has no clips.</summary>
    [Test]
    public async Task A_window_without_clipping_has_no_clips()
    {
        using var scene = new Scene();
        scene.Window.AddBox(new Rect(0f, 0f, 10f, 10f), Color.White);

        scene.RenderFrames();

        await Assert.That(scene.Frame.Clips.Length).IsEqualTo(0);
        await Assert.That(scene.Frame.Quads.Span[0].ClipIndex).IsEqualTo(0);
    }

    /// <summary>Checks that a fixed Element is not clipped by its ancestors, and an absolute one by those down from its reference.</summary>
    [Test]
    public async Task Fixed_elements_escape_clips_and_absolute_ones_follow_their_reference()
    {
        using var scene = new Scene();
        var clipping = scene.Window.AddBox(new Rect(0f, 0f, 100f, 100f), Color.White);
        clipping.Overflow = Overflow.Clip;
        var fixedChild = clipping.AddBox(new Rect(0f, 0f, 10f, 10f), Color.Black);
        fixedChild.Positioning = Positioning.Fixed;
        var reference = clipping.AddBox(new Rect(0f, 0f, 50f, 50f), Color.White);
        reference.Positioning = Positioning.Relative;
        var absolute = reference.AddBox(new Rect(0f, 0f, 10f, 10f), Color.Black);
        absolute.Positioning = Positioning.Absolute;

        scene.RenderFrames();

        var quads = scene.Frame.Quads.Span.ToArray();

        // The clipping Element and the fixed one are drawn with no clip; the reference and the absolute Element inside it are clipped by the first.
        await Assert.That(string.Join(' ', quads.Select(static quad => quad.ClipIndex))).IsEqualTo("0 0 1 1");
    }

    /// <summary>Checks the content size, the viewport size, and that the offset stays inside the content.</summary>
    [Test]
    public async Task The_offset_stays_inside_the_content()
    {
        using var scene = new Scene();
        var scroller = scene.Scroller(100f, 100f);
        for (var i = 0; i < 3; i++)
            scroller.AddBox(new Rect(0f, 0f, 100f, 80f), Color.Black);

        scroller.ScrollOffset = new Point(20f, 500f);
        scene.RenderFrames();

        await Assert.That(scroller.ScrollContentSize).IsEqualTo(new LayoutSize(100f, 240f));
        await Assert.That(scroller.ScrollViewportSize).IsEqualTo(new LayoutSize(100f, 100f));
        await Assert.That(scroller.ScrollOffset).IsEqualTo(new Point(0f, 140f));
    }

    /// <summary>Checks that scrolling moves the content in the draw list.</summary>
    [Test]
    public async Task Scrolling_moves_the_content()
    {
        using var scene = new Scene();
        var scroller = scene.Scroller(100f, 100f);
        scroller.AddBox(new Rect(0f, 0f, 100f, 80f), Color.Black);
        var second = scroller.AddBox(new Rect(0f, 0f, 100f, 80f), Color.Black);

        scroller.ScrollOffset = new Point(0f, 30f);
        scene.RenderFrames();

        await Assert.That(second.WindowPosition).IsEqualTo(new Point(0f, 50f));
        await Assert.That(scene.Frame.Quads.Span[2].Bounds).IsEqualTo(new Rect(0f, 50f, 100f, 80f));
        await Assert.That(second.LayoutBounds).IsEqualTo(new Rect(0f, 80f, 100f, 80f));
    }

    /// <summary>Checks that scrolling measures and arranges nothing.</summary>
    [Test]
    public async Task Scrolling_does_not_lay_anything_out_again()
    {
        using var scene = new Scene();
        var layout = new CountingLayout();
        var scroller = scene.Window.AddBox(new Rect(0f, 0f, 100f, 100f), Color.White);
        scroller.Layout = layout;
        scroller.Overflow = Overflow.Scroll;
        for (var i = 0; i < 3; i++)
            scroller.AddBox(new Rect(0f, 0f, 100f, 80f), Color.Black);

        scene.RenderFrames();
        var measures = layout.Measures;
        var arranges = layout.Arranges;
        for (var i = 1; i <= 5; i++)
        {
            scroller.ScrollOffset = new Point(0f, i * 10f);
            scene.RenderFrames();
        }

        await Assert.That((layout.Measures, layout.Arranges)).IsEqualTo((measures, arranges));
        await Assert.That(scroller.ScrollOffset).IsEqualTo(new Point(0f, 50f));
    }

    /// <summary>Checks that the horizontal offset is logical: a mirrored subtree scrolls from the other edge.</summary>
    [Test]
    public async Task A_mirrored_subtree_scrolls_from_the_other_edge()
    {
        using var scene = new Scene();
        var scroller = scene.Scroller(100f, 20f, LayoutAxis.Horizontal);
        scroller.FlowDirection = FlowDirection.Mirrored;
        var first = scroller.AddBox(new Rect(0f, 0f, 60f, 20f), Color.Black);
        scroller.AddBox(new Rect(0f, 0f, 60f, 20f), Color.Black);
        scroller.AddBox(new Rect(0f, 0f, 60f, 20f), Color.Black);

        scroller.ScrollOffset = new Point(30f, 0f);
        scene.RenderFrames();

        await Assert.That(scroller.ScrollContentSize).IsEqualTo(new LayoutSize(180f, 20f));
        await Assert.That(first.WindowPosition).IsEqualTo(new Point(70f, 0f));
    }

    /// <summary>Checks that a sticky Element stays at the edge of the view while its section scrolls, and leaves with the end of the section.</summary>
    [Test]
    public async Task A_sticky_element_stays_in_view_until_its_section_ends()
    {
        using var scene = new Scene();
        var scroller = scene.Scroller(100f, 100f);
        var headers = new List<Element>();
        var sections = new List<Element>();
        for (var i = 0; i < 2; i++)
        {
            var section = scroller.AddBox(new Rect(0f, 0f, 100f, 150f), Color.White);
            var header = section.AddBox(new Rect(0f, 0f, 100f, 20f), Color.Black);
            header.Positioning = Positioning.Sticky;
            header.Offsets = new PositionOffsets(Top: 0f);
            headers.Add(header);
            sections.Add(section);
        }

        var places = new List<string>();
        foreach (var offset in new[] { 0f, 40f, 140f, 200f })
        {
            scroller.ScrollOffset = new Point(0f, offset);
            scene.RenderFrames();
            places.Add($"{headers[0].WindowPosition.Y} {headers[1].WindowPosition.Y}");
        }

        await Assert.That(string.Join(" | ", places)).IsEqualTo("0 150 | 0 110 | -10 10 | -70 0");
    }

    /// <summary>Checks that a sticky Element keeps its place when nothing scrolls, and that going back to static puts it where it was.</summary>
    [Test]
    public async Task Static_again_ends_the_sticking()
    {
        using var scene = new Scene();
        var scroller = scene.Scroller(100f, 100f);
        var section = scroller.AddBox(new Rect(0f, 0f, 100f, 300f), Color.White);
        var header = section.AddBox(new Rect(0f, 0f, 100f, 20f), Color.Black);
        header.Positioning = Positioning.Sticky;
        header.Offsets = new PositionOffsets(Top: 5f);
        scroller.ScrollOffset = new Point(0f, 50f);
        scene.RenderFrames();
        var stuck = header.WindowPosition.Y;

        header.Positioning = Positioning.Static;
        scene.RenderFrames();

        await Assert.That((stuck, header.WindowPosition.Y)).IsEqualTo((5f, -50f));
    }

    /// <summary>Checks that a Signal can be bound to the scroll offset.</summary>
    [Test]
    public async Task The_scroll_offset_can_be_bound()
    {
        using var scene = new Scene();
        var scroller = scene.Scroller(100f, 100f);
        scroller.AddBox(new Rect(0f, 0f, 100f, 300f), Color.Black);
        var offset = new Signal<Point>(default);
        scroller.BindScrollOffset(offset);
        scene.RenderFrames();

        offset.Value = new Point(0f, 75f);
        scene.RenderFrames();

        await Assert.That(scroller.ScrollOffset).IsEqualTo(new Point(0f, 75f));
    }

    /// <summary>Checks that frames that scroll allocate nothing once warm.</summary>
    [Test]
    public async Task Scrolled_frames_allocate_nothing_once_warm()
    {
        using var scene = new Scene();
        var scroller = scene.Scroller(100f, 100f);
        for (var i = 0; i < 40; i++)
        {
            var row = scroller.AddBox(new Rect(0f, 0f, 100f, 20f), Color.Black);
            row.Positioning = i % 10 == 0 ? Positioning.Sticky : Positioning.Static;
            row.Offsets = new PositionOffsets(Top: 0f);
        }

        for (var i = 0; i < 10; i++)
        {
            scroller.ScrollOffset = new Point(0f, i * 7f);
            scene.RenderFrames();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 20; i++)
        {
            scroller.ScrollOffset = new Point(0f, 100f + i * 3f);
            scene.RenderFrames();
        }

        await Assert.That(GC.GetAllocatedBytesForCurrentThread() - before).IsLessThan(1024);
    }

    /// <summary>Checks that undefined overflows and infinite offsets are refused.</summary>
    [Test]
    public async Task Undefined_overflows_and_infinite_offsets_throw()
    {
        using var scene = new Scene();
        var box = scene.Window.AddBox(new Rect(0f, 0f, 10f, 10f), Color.Black);

        await Assert.That(() => box.Overflow = (Overflow)9).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => box.ScrollOffset = new Point(float.NaN, 0f)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>A stack layout that counts how often it is asked.</summary>
    private sealed class CountingLayout : ILayout
    {
        /// <summary>The stack that does the work.</summary>
        private readonly StackLayout _stack = new() { Alignment = LayoutAlignment.Start };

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
            Window = new Window(_platform, Gpu, new WindowOptions("Scrolling", new PixelSize(400, 400)));
        }

        /// <summary>Gets the recording backend.</summary>
        public RecordingGpuBackend Gpu { get; } = new();

        /// <summary>Gets the window.</summary>
        public Window Window { get; }

        /// <summary>Gets the packet of the last frame.</summary>
        public FramePacket Frame => Gpu.LastFrame;

        /// <summary>Adds a Box at the top-left corner of the window that stacks its children from the top, at their own width.</summary>
        /// <param name="width">The width, in physical pixels.</param>
        /// <param name="height">The height, in physical pixels.</param>
        /// <param name="axis">The axis the children follow each other along.</param>
        /// <returns>The Box.</returns>
        public Box Scroller(float width, float height, LayoutAxis axis = LayoutAxis.Vertical)
        {
            var box = Window.AddBox(new Rect(0f, 0f, width, height), Color.White);
            box.Layout = new StackLayout { Axis = axis, Alignment = LayoutAlignment.Start };
            box.Overflow = Overflow.Scroll;

            return box;
        }

        /// <summary>Runs the requested frame and waits until it is presented.</summary>
        public void RenderFrames()
        {
            _platform.RunPendingFrames();
            Window.Flush();
        }

        /// <inheritdoc/>
        public void Dispose() => Window.Dispose();
    }
}
