using System.Runtime.ExceptionServices;
using Gooey;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that a Signal bound to an Element property updates only that Element, until the Element or its Component is gone.</summary>
public sealed class BindingTests
{
    /// <summary>Checks that a Binding made while a Component mounts draws the current value, and that a write changes only the bound Element without running the Component again.</summary>
    [Test]
    public async Task A_bound_property_has_the_current_value_at_mount_and_follows_later_writes()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var fill = new Signal<Color>(Color.White);
        var runs = 0;

        headless.Window.Mount(
            (setup, color) =>
            {
                runs++;
                var box = setup.AddBox(At(1f), Color.Black);
                box.AddBox(At(2f), Color.Black).BindFill(color);

                return box;
            },
            fill);
        headless.RenderFrames();
        var mounted = Fills(gpu.LastFrame);
        fill.Value = Color.Black;
        headless.RenderFrames();

        await Assert.That(mounted.SequenceEqual([Color.Black, Color.White])).IsTrue();
        await Assert.That(Fills(gpu.LastFrame).SequenceEqual([Color.Black, Color.Black])).IsTrue();
        await Assert.That(runs).IsEqualTo(1);
        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(2);
    }

    /// <summary>Checks that every property of the built-in primitives can be bound.</summary>
    [Test]
    public async Task Every_property_of_the_built_in_primitives_can_be_bound()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        var window = headless.Window;
        var box = window.AddBox(At(1f), Color.Black);
        var text = window.AddText(new Point(1f, 1f), "before", new Font("Segoe UI", 12f), Color.Black);

        box.BindBounds(new Signal<Rect>(At(5f)));
        box.BindFill(new Signal<Color>(Color.White));
        box.BindCornerRadius(new Signal<float>(3f));
        text.BindContent(new Signal<string>("after"));
        text.BindFont(new Signal<Font>(new Font("Segoe UI", 20f)));
        text.BindColor(new Signal<Color>(Color.White));
        text.BindOrigin(new Signal<Point>(new Point(7f, 9f)));

        await Assert.That(box.Bounds).IsEqualTo(At(5f));
        await Assert.That(box.Fill).IsEqualTo(Color.White);
        await Assert.That(box.CornerRadius).IsEqualTo(3f);
        await Assert.That(text.Content).IsEqualTo("after");
        await Assert.That(text.Font).IsEqualTo(new Font("Segoe UI", 20f));
        await Assert.That(text.Color).IsEqualTo(Color.White);
        await Assert.That(text.Origin).IsEqualTo(new Point(7f, 9f));
    }

    /// <summary>Checks that a write of an equal value presents nothing, and that several writes before a frame present one frame with the last value.</summary>
    [Test]
    public async Task Writes_present_one_frame_with_the_last_value_and_equal_writes_present_none()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var radius = new Signal<float>(1f);
        headless.Window.AddBox(At(1f), Color.Black).BindCornerRadius(radius);
        headless.RenderFrames();

        radius.Value = 1f;
        headless.RenderFrames();
        var afterEqual = headless.Timeline.FramesPresented;
        radius.Value = 2f;
        radius.Value = 3f;
        headless.RenderFrames();
        headless.RenderFrames();

        await Assert.That(afterEqual).IsEqualTo(1);
        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(2);
        await Assert.That(gpu.LastFrame.Quads.Span[0].CornerRadius).IsEqualTo(3f);
    }

    /// <summary>Checks that a write from another thread waits for the next frame boundary, and that an idle window wakes up for it.</summary>
    [Test]
    public async Task A_write_from_another_thread_takes_effect_at_the_next_frame_boundary()
    {
        var (beforeFrame, afterFrame, frames) = RunOnNewThread(static () =>
        {
            using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
            var radius = new Signal<float>(1f);
            var box = headless.Window.AddBox(At(1f), Color.Black);
            box.BindCornerRadius(radius);
            headless.RenderFrames();

            var writer = new Thread(() =>
            {
                radius.Value = 2f;
                radius.Value = 3f;
            });
            writer.Start();
            writer.Join();
            var before = box.CornerRadius;
            headless.RenderFrames();
            headless.RenderFrames();

            return (before, box.CornerRadius, headless.Timeline.FramesPresented);
        });

        await Assert.That(beforeFrame).IsEqualTo(1f);
        await Assert.That(afterFrame).IsEqualTo(3f);
        await Assert.That(frames).IsEqualTo(2);
    }

    /// <summary>Checks that unmounting a Component ends its Bindings, also one on an Element outside it.</summary>
    [Test]
    public async Task A_binding_ends_when_its_component_is_unmounted()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        var outside = headless.Window.AddBox(At(1f), Color.Black);
        var radius = new Signal<float>(1f);
        var mounted = headless.Window.Mount(
            (setup, target) =>
            {
                var box = setup.AddBox(At(2f), Color.Black);
                box.BindCornerRadius(radius);
                target.BindCornerRadius(radius);

                return box;
            },
            outside);

        mounted.Remove();
        headless.RenderFrames();
        radius.Value = 5f;
        headless.RenderFrames();

        await Assert.That(outside.CornerRadius).IsEqualTo(1f);
        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(1);
    }

    /// <summary>Checks that a Binding made outside a Component lasts as long as its Element, and never reaches the Element that reuses its storage.</summary>
    [Test]
    public async Task A_binding_outside_a_component_lasts_as_long_as_its_element()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        var radius = new Signal<float>(1f);
        var parent = headless.Window.AddBox(At(1f), Color.Black);
        var child = parent.AddBox(At(2f), Color.Black);
        child.BindCornerRadius(radius);

        GC.Collect();
        radius.Value = 2f;
        var whileAlive = child.CornerRadius;
        parent.Remove();
        var reused = headless.Window.AddBox(At(3f), Color.Black);
        var other = reused.AddBox(At(4f), Color.Black);
        radius.Value = 6f;

        await Assert.That(whileAlive).IsEqualTo(2f);
        await Assert.That(reused.CornerRadius).IsEqualTo(0f);
        await Assert.That(other.CornerRadius).IsEqualTo(0f);
    }

    /// <summary>Checks that disposing a Binding ends it and leaves the other Bindings of the Element.</summary>
    [Test]
    public async Task Disposing_a_binding_leaves_the_other_bindings_of_the_element()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        var box = headless.Window.AddBox(At(1f), Color.Black);
        var radius = new Signal<float>(1f);
        var fill = new Signal<Color>(Color.Black);
        var bounds = new Signal<Rect>(At(1f));
        box.BindBounds(bounds);
        var middle = box.BindCornerRadius(radius);
        box.BindFill(fill);

        middle.Dispose();
        middle.Dispose();
        radius.Value = 4f;
        fill.Value = Color.White;
        bounds.Value = At(8f);
        var afterDispose = (box.CornerRadius, box.Fill, box.Bounds);
        box.Remove();
        fill.Value = Color.Black;

        await Assert.That(afterDispose).IsEqualTo((1f, Color.White, At(8f)));
    }

    /// <summary>Checks that a write to a bound Signal shows in the Frame Timeline and the Invalidation Causes.</summary>
    [Test]
    public async Task A_write_to_a_bound_signal_presents_one_frame_with_a_recorded_cause()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        var content = new Signal<string>("one");
        var font = new Font("Segoe UI", 12f);
        var bound = headless.Window.AddText(new Point(1f, 1f), "", font, Color.Black);
        bound.BindContent(content);
        headless.Window.AddText(new Point(1f, 20f), "other", font, Color.Black);
        headless.RenderFrames();
        using var log = InvalidationCauseLog.Start(16);

        content.Value = "two";
        headless.RenderFrames();
        headless.Timeline.TryGetLatest(out var frame);
        var causes = log.ToArray();

        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(2);
        await Assert.That(frame.ShapedTextElements).IsEqualTo(1);
        await Assert.That(causes.Length).IsEqualTo(2);
        await Assert.That(causes[0].SignalId).IsEqualTo(content.Id);
        await Assert.That(causes[0].Reason).IsEqualTo(InvalidationReason.SignalWrite);
        await Assert.That(causes[1].Element).IsEqualTo(bound.Id);
        await Assert.That(causes[1].Reason).IsEqualTo(InvalidationReason.ElementChanged);
    }

    /// <summary>Checks that a write to a bound Signal allocates nothing.</summary>
    [Test]
    public async Task A_write_to_a_bound_signal_allocates_nothing()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        var radius = new Signal<float>(1f);
        headless.Window.AddBox(At(1f), Color.Black).BindCornerRadius(radius);
        radius.Value = 2f;

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++)
            radius.Value = i;

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(allocated).IsEqualTo(0);
    }

    /// <summary>Checks that a property an app declares on its own Element handle can be bound.</summary>
    [Test]
    public async Task A_property_an_app_declares_can_be_bound()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        var level = new Signal<float>(0.5f);
        var meter = new Meter(headless.Window.AddBox(new Rect(0f, 0f, 0f, 4f), Color.Black));

        meter.BindLevel(level);
        var bound = meter.Bar.Bounds.Width;
        level.Value = 1f;

        await Assert.That(bound).IsEqualTo(20f);
        await Assert.That(meter.Bar.Bounds.Width).IsEqualTo(40f);
    }

    /// <summary>Helper: a square at a horizontal position.</summary>
    /// <param name="x">The position.</param>
    /// <returns>The rectangle.</returns>
    private static Rect At(float x) => new(x, 1f, 4f, 4f);

    /// <summary>Helper: the fill of each quad of a frame.</summary>
    /// <param name="frame">The frame.</param>
    /// <returns>The fills, in draw order.</returns>
    private static Color[] Fills(FramePacket frame) => [.. frame.Quads.ToArray().Select(static quad => quad.Color)];

    /// <summary>Helper: runs code on a new thread, which has its own Frame Queue, and returns its result.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="body">The code to run.</param>
    /// <returns>What <paramref name="body"/> returned.</returns>
    private static T RunOnNewThread<T>(Func<T> body)
    {
        T result = default!;
        ExceptionDispatchInfo? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                result = body();
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
        });
        thread.Start();
        thread.Join();

        failure?.Throw();

        return result;
    }
}

/// <summary>Helper: an Element handle an app declares, which shows a level as the width of a Box.</summary>
/// <param name="bar">The Box.</param>
public readonly partial struct Meter(Box bar)
{
    /// <summary>Gets the Box.</summary>
    public Box Bar { get; } = bar;

    /// <summary>Gets or sets the level, from 0 to 1.</summary>
    [SignalBindable]
    public float Level
    {
        get => Bar.Bounds.Width / 40f;
        set
        {
            var bar = Bar;
            bar.Bounds = bar.Bounds with { Width = value * 40f };
        }
    }

    /// <summary>Gets the Meter as an Element.</summary>
    /// <param name="meter">The Meter.</param>
    /// <returns>The Element of its Box.</returns>
    public static implicit operator Element(Meter meter) => meter.Bar;
}
