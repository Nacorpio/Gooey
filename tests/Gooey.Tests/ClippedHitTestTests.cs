using Gooey;
using Gooey.Input;
using Gooey.Platform;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that hit testing answers with what the last frame drew: clipped-away, scrolled-out and unbuilt content takes no input.</summary>
public sealed class ClippedHitTestTests
{
    /// <summary>Checks that the part of a child outside the clip of its parent is not hit, and the part inside is.</summary>
    [Test]
    public async Task The_part_of_a_child_outside_the_clip_of_its_parent_is_not_hit()
    {
        using var scene = Open();
        var parent = scene.Window.AddBox(new Rect(0f, 0f, 30f, 30f), Color.White);
        parent.Overflow = Overflow.Clip;
        var child = parent.AddBox(new Rect(0f, 0f, 60f, 40f), Color.Black);
        scene.RenderFrames();

        await Assert.That(scene.Window.HitTest(new Point(10f, 10f))?.Id).IsEqualTo(child.Id);
        await Assert.That(scene.Window.HitTest(new Point(40f, 10f))).IsNull();
        await Assert.That(scene.Window.HitTest(new Point(10f, 35f))).IsNull();
    }

    /// <summary>Checks that a clipped child does not take input from an Element drawn below it, which shows through where the clip cuts.</summary>
    [Test]
    public async Task The_element_below_is_hit_where_a_clip_cuts_a_child()
    {
        using var scene = Open();
        var below = scene.Window.AddBox(new Rect(0f, 0f, 64f, 48f), Color.White);
        var parent = scene.Window.AddBox(new Rect(0f, 0f, 30f, 30f), Color.Black);
        parent.Overflow = Overflow.Clip;
        _ = parent.AddBox(new Rect(0f, 0f, 60f, 40f), Color.White);
        scene.RenderFrames();

        await Assert.That(scene.Window.HitTest(new Point(40f, 10f))?.Id).IsEqualTo(below.Id);
    }

    /// <summary>Checks that the rounded corners of a clip cut a child, so the corner is not a hit.</summary>
    [Test]
    public async Task The_rounded_corners_of_a_clip_cut_a_child()
    {
        using var scene = Open();
        var parent = scene.Window.AddBox(new Rect(0f, 0f, 40f, 40f), Color.White, 20f);
        parent.Overflow = Overflow.Clip;
        var child = parent.AddBox(new Rect(0f, 0f, 40f, 40f), Color.Black);
        scene.RenderFrames();

        await Assert.That(scene.Window.HitTest(new Point(1f, 1f))).IsNull();
        await Assert.That(scene.Window.HitTest(new Point(20f, 20f))?.Id).IsEqualTo(child.Id);
        await Assert.That(scene.Window.HitTest(new Point(20f, 1f))?.Id).IsEqualTo(child.Id);
    }

    /// <summary>Checks that nested clips cut each other, so a point inside the inner Element but outside the outer one is not a hit.</summary>
    [Test]
    public async Task Nested_clips_cut_each_other()
    {
        using var scene = Open();
        var outer = scene.Window.AddBox(new Rect(0f, 0f, 40f, 40f), Color.White);
        outer.Overflow = Overflow.Clip;
        var inner = outer.AddBox(new Rect(20f, 20f, 40f, 40f), Color.White);
        inner.Overflow = Overflow.Clip;
        var leaf = inner.AddBox(new Rect(0f, 0f, 100f, 100f), Color.Black);
        scene.RenderFrames();

        await Assert.That(scene.Window.HitTest(new Point(30f, 30f))?.Id).IsEqualTo(leaf.Id);
        await Assert.That(scene.Window.HitTest(new Point(50f, 30f))).IsNull();
    }

    /// <summary>Checks that scrolling moves what is hit: after a frame, the point gets the Element that is drawn there.</summary>
    [Test]
    public async Task Scrolling_moves_what_is_hit_with_the_frame_that_draws_it()
    {
        using var scene = Open();
        var scroller = scene.Window.AddBox(new Rect(0f, 0f, 60f, 40f), Color.White);
        scroller.Overflow = Overflow.Scroll;
        var first = scroller.AddBox(new Rect(0f, 0f, 60f, 30f), Color.Black);
        var second = scroller.AddBox(new Rect(0f, 30f, 60f, 30f), Color.White);
        var third = scroller.AddBox(new Rect(0f, 60f, 60f, 30f), Color.Black);
        scene.RenderFrames();
        var before = (scene.Window.HitTest(new Point(5f, 5f))?.Id, scene.Window.HitTest(new Point(5f, 35f))?.Id);

        scroller.ScrollOffset = new Point(0f, 30f);
        scene.RenderFrames();
        var after = (scene.Window.HitTest(new Point(5f, 5f))?.Id, scene.Window.HitTest(new Point(5f, 35f))?.Id);

        await Assert.That(before).IsEqualTo((first.Id, second.Id));
        await Assert.That(after).IsEqualTo((second.Id, third.Id));
    }

    /// <summary>Checks that content scrolled below the view of its scroller is not hit, even where it lies over another Element.</summary>
    [Test]
    public async Task Content_scrolled_out_of_the_view_is_not_hit()
    {
        using var scene = Open();
        var below = scene.Window.AddBox(new Rect(0f, 0f, 64f, 48f), Color.White);
        var scroller = scene.Window.AddBox(new Rect(0f, 0f, 60f, 20f), Color.White);
        scroller.Overflow = Overflow.Scroll;
        _ = scroller.AddBox(new Rect(0f, 0f, 60f, 30f), Color.Black);
        var last = scroller.AddBox(new Rect(0f, 30f, 60f, 30f), Color.Black);
        scene.RenderFrames();

        scroller.ScrollOffset = new Point(0f, 30f);
        scene.RenderFrames();

        await Assert.That(scene.Window.HitTest(new Point(5f, 5f))?.Id).IsEqualTo(last.Id);
        await Assert.That(scene.Window.HitTest(new Point(5f, 35f))?.Id).IsEqualTo(below.Id);
    }

    /// <summary>Checks that of a virtualized list, every point of the view gets the Element drawn there, and only built items can be hit.</summary>
    [Test]
    public async Task Only_realized_items_of_a_virtualized_list_are_hit_and_they_are_the_ones_drawn()
    {
        using var scene = new VirtualScene();
        var (scroller, _) = scene.List(100_000);
        scene.RenderFrames();
        scroller.ScrollOffset = new Point(0f, 123_456f);
        scene.RenderFrames();

        var mismatches = 0;
        var hits = 0;
        for (var y = 1f; y < 400f; y += 7f)
        {
            var point = new Point(100f, y);
            var hit = scene.Window.HitTest(point);
            var drawn = scene.TopmostQuadAt(point);
            if (hit is not { } element || drawn is not { } quad)
            {
                mismatches++;
                continue;
            }

            hits++;
            var bounds = new Rect(element.WindowPosition.X, element.WindowPosition.Y, element.LayoutBounds.Width, element.LayoutBounds.Height);
            if (bounds != quad.Bounds)
                mismatches++;
        }

        await Assert.That(mismatches).IsEqualTo(0);
        await Assert.That(hits).IsGreaterThan(40);
        await Assert.That(scene.Window.HitTest(new Point(500f, 100f))).IsNull();
    }

    /// <summary>Opens a window of 64 by 48 pixels over fake fonts.</summary>
    /// <returns>The scene.</returns>
    private static FakeFontScene Open() => new(new RecordingGpuBackend());

    /// <summary>A decoder for platforms without one, which these tests do not need.</summary>
    private sealed class NoPictures : IPictureDecoder
    {
        /// <inheritdoc/>
        public Picture Decode(ReadOnlySpan<byte> encoded) => throw new NotSupportedException("These tests decode no pictures.");
    }

    /// <summary>A window of 400 by 400 pixels over a recording backend, with a virtualized list in a scrolling Box.</summary>
    private sealed class VirtualScene : IDisposable
    {
        /// <summary>The platform of the window.</summary>
        private readonly HeadlessPlatform _platform;

        /// <summary>Opens the window.</summary>
        public VirtualScene()
        {
            _platform = new HeadlessPlatform { Fonts = new FakeFontSystem(), PictureDecoder = new NoPictures() };
            Window = new Window(_platform, Gpu, new WindowOptions("Clipped hit testing", new PixelSize(400, 400)));
        }

        /// <summary>Gets the recording backend.</summary>
        public RecordingGpuBackend Gpu { get; } = new();

        /// <summary>Gets the window.</summary>
        public Window Window { get; }

        /// <summary>Adds a scrolling Box of 400 by 400 pixels with a virtualized list inside.</summary>
        /// <param name="count">The number of items, whose rows are 20 to 69 pixels high.</param>
        /// <returns>The scrolling Box and the list.</returns>
        public (Box Scroller, Element List) List(int count)
        {
            var items = new SignalCollection<float>(Enumerable.Range(0, count).Select(static index => 20f + (index % 50)));
            var scroller = Window.AddBox(new Rect(0f, 0f, 400f, 400f), Color.White);
            scroller.Overflow = Overflow.Scroll;
            var list = scroller.MountVirtual(items, static (setup, item) => setup.AddBox(new Rect(0f, 0f, 0f, item.Item.Value), Color.Black), new VirtualListLayout { EstimatedItemHeight = 20f });

            return (scroller, list);
        }

        /// <summary>Finds the quad the last frame drew last at a point, which is what the user sees there.</summary>
        /// <param name="point">The point.</param>
        /// <returns>The quad, or <see langword="null"/> when none covers the point.</returns>
        public Quad? TopmostQuadAt(Point point)
        {
            var quads = Gpu.LastFrame.Quads.Span;
            var clips = Gpu.LastFrame.Clips.Span;
            for (var i = quads.Length - 1; i >= 0; i--)
            {
                var bounds = quads[i].Bounds;
                var clip = clips.Length == 0 ? default : clips[quads[i].ClipIndex].Bounds;
                var isClipped = quads[i].ClipIndex != 0 && !(point.X >= clip.X && point.X < clip.X + clip.Width && point.Y >= clip.Y && point.Y < clip.Y + clip.Height);
                if (!isClipped && point.X >= bounds.X && point.X < bounds.X + bounds.Width && point.Y >= bounds.Y && point.Y < bounds.Y + bounds.Height)
                    return quads[i];
            }

            return null;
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
