using Gooey;
using Gooey.Commands;
using Gooey.Input;
using Gooey.Platform;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that a wheel or touch pan Input Event scrolls the nearest scrolling Element, chains to the next one, and can be replaced.</summary>
public sealed class WheelScrollingTests
{
    /// <summary>Checks that a wheel turn over a scrolling Element's content scrolls it.</summary>
    [Test]
    public async Task The_wheel_scrolls_the_element_under_the_pointer()
    {
        using var scene = Open();
        var scroller = Scroller(scene.Window, new Rect(0f, 0f, 60f, 40f), 90f);
        scene.RenderFrames();

        scene.SendWheel(new Point(10f, 10f), 0f, 20f);

        await Assert.That(scroller.ScrollOffset).IsEqualTo(new Point(0f, 20f));
    }

    /// <summary>Checks that the offset stays inside the content at both ends.</summary>
    [Test]
    public async Task The_wheel_stops_at_both_ends_of_the_content()
    {
        using var scene = Open();
        var scroller = Scroller(scene.Window, new Rect(0f, 0f, 60f, 40f), 90f);
        scene.RenderFrames();

        scene.SendWheel(new Point(10f, 10f), 0f, 1000f);
        var end = scroller.ScrollOffset;
        scene.SendWheel(new Point(10f, 10f), 0f, -1000f);

        await Assert.That(end).IsEqualTo(new Point(0f, 50f));
        await Assert.That(scroller.ScrollOffset).IsEqualTo(new Point(0f, 0f));
    }

    /// <summary>Checks that scrolling by the wheel moves what is hit in the next frame.</summary>
    [Test]
    public async Task Scrolling_by_the_wheel_moves_what_is_hit()
    {
        using var scene = Open();
        var scroller = scene.Window.AddBox(new Rect(0f, 0f, 60f, 40f), Color.White);
        scroller.Overflow = Overflow.Scroll;
        var first = scroller.AddBox(new Rect(0f, 0f, 60f, 30f), Color.Black);
        var second = scroller.AddBox(new Rect(0f, 30f, 60f, 30f), Color.White);
        _ = scroller.AddBox(new Rect(0f, 60f, 60f, 30f), Color.Black);
        scene.RenderFrames();

        scene.SendWheel(new Point(5f, 5f), 0f, 30f);
        scene.RenderFrames();

        await Assert.That(scene.Window.HitTest(new Point(5f, 5f))?.Id).IsEqualTo(second.Id);
        await Assert.That(first.WindowPosition).IsEqualTo(new Point(0f, -30f));
    }

    /// <summary>Checks that a horizontal wheel report scrolls along the flow.</summary>
    [Test]
    public async Task A_horizontal_report_scrolls_along_the_flow()
    {
        using var scene = Open();
        var scroller = scene.Window.AddBox(new Rect(0f, 0f, 40f, 40f), Color.White);
        scroller.Overflow = Overflow.Scroll;
        _ = scroller.AddBox(new Rect(0f, 0f, 100f, 20f), Color.Black);
        scene.RenderFrames();

        scene.SendWheel(new Point(10f, 10f), 25f, 0f);

        await Assert.That(scroller.ScrollOffset).IsEqualTo(new Point(25f, 0f));
    }

    /// <summary>Checks that Shift turns a vertical distance into a horizontal one.</summary>
    [Test]
    public async Task Shift_turns_a_vertical_distance_into_a_horizontal_one()
    {
        using var scene = Open();
        var scroller = scene.Window.AddBox(new Rect(0f, 0f, 40f, 40f), Color.White);
        scroller.Overflow = Overflow.Scroll;
        _ = scroller.AddBox(new Rect(0f, 0f, 100f, 20f), Color.Black);
        scene.RenderFrames();

        scene.SendWheel(new Point(10f, 10f), 0f, 15f, KeyModifiers.Shift);

        await Assert.That(scroller.ScrollOffset).IsEqualTo(new Point(15f, 0f));
    }

    /// <summary>Checks that a touch pan scrolls like a wheel.</summary>
    [Test]
    public async Task A_touch_pan_scrolls_like_the_wheel()
    {
        using var scene = Open();
        var scroller = Scroller(scene.Window, new Rect(0f, 0f, 60f, 40f), 90f);
        scene.RenderFrames();

        scene.SendWheel(new Point(10f, 10f), 0f, 12f, device: PointerDevice.Touch);

        await Assert.That(scroller.ScrollOffset).IsEqualTo(new Point(0f, 12f));
    }

    /// <summary>Checks that the nearest scroller scrolls first, and the next one only once the first is at the end of its range.</summary>
    [Test]
    public async Task A_nested_scroller_passes_the_wheel_on_at_the_end_of_its_range()
    {
        using var scene = Open();
        var outer = scene.Window.AddBox(new Rect(0f, 0f, 60f, 45f), Color.White);
        outer.Overflow = Overflow.Scroll;
        var inner = Scroller(outer, new Rect(0f, 0f, 60f, 30f), 60f);
        _ = outer.AddBox(new Rect(0f, 30f, 60f, 60f), Color.White);
        scene.RenderFrames();
        var at = new Point(10f, 10f);

        scene.SendWheel(at, 0f, 20f);
        var first = (inner.ScrollOffset.Y, outer.ScrollOffset.Y);
        scene.SendWheel(at, 0f, 20f);
        var second = (inner.ScrollOffset.Y, outer.ScrollOffset.Y);
        scene.SendWheel(at, 0f, 20f);
        var third = (inner.ScrollOffset.Y, outer.ScrollOffset.Y);

        await Assert.That(first).IsEqualTo((20f, 0f));
        await Assert.That(second).IsEqualTo((30f, 0f));
        await Assert.That(third).IsEqualTo((30f, 20f));
    }

    /// <summary>Checks that scrolling back works through the chain too: the inner scroller at its start passes the wheel up.</summary>
    [Test]
    public async Task A_nested_scroller_at_its_start_passes_an_upward_wheel_on()
    {
        using var scene = Open();
        var outer = scene.Window.AddBox(new Rect(0f, 0f, 60f, 45f), Color.White);
        outer.Overflow = Overflow.Scroll;
        var inner = Scroller(outer, new Rect(0f, 0f, 60f, 30f), 60f);
        _ = outer.AddBox(new Rect(0f, 30f, 60f, 60f), Color.White);
        outer.ScrollOffset = new Point(0f, 30f);
        scene.RenderFrames();

        scene.SendWheel(new Point(10f, 35f), 0f, -10f);

        await Assert.That((inner.ScrollOffset.Y, outer.ScrollOffset.Y)).IsEqualTo((0f, 20f));
    }

    /// <summary>Checks that a wheel report over an Element that is not inside a scroller, or over empty area, changes nothing.</summary>
    [Test]
    public async Task The_wheel_over_no_scroller_changes_nothing()
    {
        using var scene = Open();
        var scroller = Scroller(scene.Window, new Rect(0f, 0f, 30f, 40f), 90f);
        scene.RenderFrames();

        scene.SendWheel(new Point(60f, 10f), 0f, 20f);
        scene.SendWheel(new Point(10f, 44f), 0f, 20f);

        await Assert.That(scroller.ScrollOffset).IsEqualTo(new Point(0f, 0f));
    }

    /// <summary>Checks that setting the overflow attaches the built-in Behavior, and leaving it detaches it.</summary>
    [Test]
    public async Task Setting_the_overflow_attaches_and_detaches_the_wheel_behavior()
    {
        using var scene = Open();
        var box = scene.Window.AddBox(new Rect(0f, 0f, 60f, 40f), Color.White);
        var visible = box.FindBehavior<WheelScrollBehavior>();

        box.Overflow = Overflow.Scroll;
        var scrolling = box.FindBehavior<WheelScrollBehavior>();
        var owner = scrolling?.Owner;
        box.Overflow = Overflow.Clip;
        var clipping = box.FindBehavior<WheelScrollBehavior>();
        box.Overflow = Overflow.Scroll;
        box.Overflow = Overflow.Scroll;

        await Assert.That(visible).IsNull();
        await Assert.That(scrolling).IsNotNull();
        await Assert.That(owner).IsEqualTo(box.Id);
        await Assert.That(clipping).IsNull();
        await Assert.That(box.FindBehavior<WheelScrollBehavior>()).IsNotNull();
    }

    /// <summary>Checks that an app replaces the scrolling by removing the Behavior and adding its own.</summary>
    [Test]
    public async Task An_app_replaces_the_wheel_behavior()
    {
        using var scene = Open();
        var scroller = Scroller(scene.Window, new Rect(0f, 0f, 60f, 40f), 90f);
        scene.RenderFrames();
        var custom = new CountsWheel();

        scroller.RemoveBehavior(scroller.FindBehavior<WheelScrollBehavior>()!);
        scroller.AddBehavior(custom);
        scene.SendWheel(new Point(10f, 10f), 0f, 3f);

        await Assert.That(custom.Seen).IsEqualTo(1);
        await Assert.That(scroller.ScrollOffset).IsEqualTo(new Point(0f, 0f));
    }

    /// <summary>Checks that an Interceptor that handles the event keeps the scroller from seeing it.</summary>
    [Test]
    public async Task An_interceptor_can_stop_the_wheel_from_scrolling()
    {
        using var scene = Open();
        var scroller = Scroller(scene.Window, new Rect(0f, 0f, 60f, 40f), 90f);
        scene.Window.Root.Intercept<WheelInput>(static (in WheelInput _, ref InputContext context) => context.Handle());
        scene.RenderFrames();

        scene.SendWheel(new Point(10f, 10f), 0f, 20f);

        await Assert.That(scroller.ScrollOffset).IsEqualTo(new Point(0f, 0f));
    }

    /// <summary>Checks that a Behavior below the scroller that handles the event keeps the scroller from scrolling.</summary>
    [Test]
    public async Task A_behavior_below_the_scroller_can_handle_the_wheel_first()
    {
        using var scene = Open();
        var scroller = scene.Window.AddBox(new Rect(0f, 0f, 60f, 40f), Color.White);
        scroller.Overflow = Overflow.Scroll;
        var child = scroller.AddBox(new Rect(0f, 0f, 60f, 90f), Color.Black);
        var custom = child.AddBehavior(new CountsWheel());
        scene.RenderFrames();

        scene.SendWheel(new Point(10f, 10f), 0f, 20f);

        await Assert.That(custom.Seen).IsEqualTo(1);
        await Assert.That(scroller.ScrollOffset).IsEqualTo(new Point(0f, 0f));
    }

    /// <summary>Checks that the Input Event holds the wheel case without boxing it, and reports its kind.</summary>
    [Test]
    public async Task A_wheel_input_event_holds_the_wheel_case()
    {
        var input = new InputEvent(new WheelInput(new Point(1f, 2f), 3f, 4f));

        var isWheel = input.TryGetValue(out WheelInput wheel);
        var isPointer = input.TryGetValue(out PointerInput _);

        await Assert.That(input.Kind).IsEqualTo(InputEventKind.Wheel);
        await Assert.That(input.HasValue).IsTrue();
        await Assert.That(isWheel).IsTrue();
        await Assert.That(isPointer).IsFalse();
        await Assert.That((wheel.DeltaX, wheel.DeltaY)).IsEqualTo((3f, 4f));
        await Assert.That(WheelInput.TryGet(input, out var other) && other == wheel).IsTrue();
    }

    /// <summary>Checks that wheeling a virtualized list of 100,000 items allocates nothing per frame once warm.</summary>
    [Test]
    [NotInParallel]
    public async Task Wheeling_a_virtualized_list_of_100000_items_allocates_nothing()
    {
        using var scene = new VirtualScene();
        var scroller = scene.List(100_000);
        scene.RenderFrames();
        var at = new Point(100f, 100f);

        // Going over the range once builds the most children it ever needs in view, and measures the items in it.
        for (var i = 0; i < 60; i++)
        {
            scene.SendWheel(at, 0f, 53f);
            scene.RenderFrames();
        }

        AllocationWarmUp.Run(i =>
        {
            scene.SendWheel(at, 0f, i % 2 == 0 ? -37f : 37f);
            scene.RenderFrames();
            _ = scene.Window.HitTest(at);
        });

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 60; i++)
        {
            scene.SendWheel(at, 0f, -37f);
            scene.RenderFrames();
            _ = scene.Window.HitTest(at);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(allocated).IsEqualTo(0L);
        await Assert.That(scroller.ScrollOffset.Y).IsGreaterThan(0f);
    }

    /// <summary>Checks that the wheel moves a virtualized list to the items it asks for.</summary>
    [Test]
    public async Task The_wheel_scrolls_a_virtualized_list()
    {
        using var scene = new VirtualScene();
        var scroller = scene.List(100_000);
        scene.RenderFrames();

        for (var i = 0; i < 10; i++)
        {
            scene.SendWheel(new Point(100f, 100f), 0f, 400f);
            scene.RenderFrames();
        }

        await Assert.That(scroller.ScrollOffset.Y).IsEqualTo(4000f);
        await Assert.That(scene.Window.HitTest(new Point(100f, 100f))).IsNotNull();
    }

    /// <summary>Opens a window of 64 by 48 pixels over fake fonts.</summary>
    /// <returns>The scene.</returns>
    private static FakeFontScene Open() => new(new RecordingGpuBackend());

    /// <summary>Adds a scrolling Box with one child as high as a content height.</summary>
    /// <param name="parent">The parent, a window or an Element.</param>
    /// <param name="bounds">The rectangle of the scrolling Box.</param>
    /// <param name="contentHeight">The height of the content.</param>
    /// <returns>The scrolling Box.</returns>
    private static Box Scroller(Window parent, Rect bounds, float contentHeight)
    {
        var scroller = parent.AddBox(bounds, Color.White);
        scroller.Overflow = Overflow.Scroll;
        _ = scroller.AddBox(new Rect(0f, 0f, bounds.Width, contentHeight), Color.Black);

        return scroller;
    }

    /// <summary>Adds a scrolling Box with one child as high as a content height.</summary>
    /// <param name="parent">The parent Element.</param>
    /// <param name="bounds">The rectangle of the scrolling Box.</param>
    /// <param name="contentHeight">The height of the content.</param>
    /// <returns>The scrolling Box.</returns>
    private static Box Scroller(Box parent, Rect bounds, float contentHeight)
    {
        var scroller = parent.AddBox(bounds, Color.White);
        scroller.Overflow = Overflow.Scroll;
        _ = scroller.AddBox(new Rect(0f, 0f, bounds.Width, contentHeight), Color.Black);

        return scroller;
    }

    /// <summary>A Behavior that counts and handles every wheel report.</summary>
    private sealed class CountsWheel : Behavior
    {
        /// <summary>Gets the number of wheel reports it saw.</summary>
        public int Seen { get; private set; }

        /// <inheritdoc/>
        public override void Handle(in InputEvent input, ref InputContext context)
        {
            if (!input.TryGetValue(out WheelInput _))
                return;

            Seen++;
            context.Handle();
        }
    }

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
            Window = new Window(_platform, new RecordingGpuBackend(), new WindowOptions("Wheel scrolling", new PixelSize(400, 400)));
        }

        /// <summary>Gets the window.</summary>
        public Window Window { get; }

        /// <summary>Adds a scrolling Box of 400 by 400 pixels with a virtualized list inside.</summary>
        /// <param name="count">The number of items, whose rows are 20 to 69 pixels high.</param>
        /// <returns>The scrolling Box.</returns>
        public Box List(int count)
        {
            var items = new SignalCollection<float>(Enumerable.Range(0, count).Select(static index => 20f + (index % 50)));
            var scroller = Window.AddBox(new Rect(0f, 0f, 400f, 400f), Color.White);
            scroller.Overflow = Overflow.Scroll;
            _ = scroller.MountVirtual(items, static (setup, item) => setup.AddBox(new Rect(0f, 0f, 0f, item.Item.Value), Color.Black), new VirtualListLayout { EstimatedItemHeight = 20f });

            return scroller;
        }

        /// <inheritdoc cref="HeadlessPlatform.SendWheel"/>
        public void SendWheel(Point position, float deltaX, float deltaY) => _platform.SendWheel(position, deltaX, deltaY);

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
