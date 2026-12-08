using Gooey;
using Gooey.Diagnostics;
using Gooey.Input;
using Gooey.Testing;

/// <summary>Tests the record of the route of each Input Event.</summary>
public sealed class InputRouteLogTests
{
    /// <summary>Checks the route of an event that a Behavior handled.</summary>
    [Test]
    public async Task A_handled_event_records_every_handler_it_reached_and_the_one_that_handled_it()
    {
        using var scene = Open(out var parent, out var child);
        scene.Window.Root.Intercept<PointerInput>(static (in PointerInput _, ref InputContext _) => { }, "root-spy");
        child.AddBehavior(new Plain { Label = "child-pass" });
        child.AddBehavior(new Plain { Label = "child-handler", Handles = true });
        parent.AddBehavior(new Plain { Label = "parent-never" });
        scene.Window.InputRoute.Start();

        scene.SendPointer(PointerEventKind.Press, new Point(12f, 12f));

        var (record, steps) = Read(scene.Window);
        await Assert.That(record.Kind).IsEqualTo(InputEventKind.Pointer);
        await Assert.That(record.PointerKind).IsEqualTo(PointerEventKind.Press);
        await Assert.That(record.Target).IsEqualTo(child.Id);
        await Assert.That(record.IsHandled).IsTrue();
        await Assert.That(string.Join(",", steps.Select(static step => step.Label))).IsEqualTo("root-spy,child-pass,child-handler");
        await Assert.That(string.Join(",", steps.Select(static step => step.IsHandled))).IsEqualTo("False,False,True");
        await Assert.That(steps[0].IsInterceptor).IsTrue();
        await Assert.That(steps[2].Phase).IsEqualTo(InputPhase.Target);
    }

    /// <summary>Checks the route of an event that an Interceptor handled before any Behavior saw it.</summary>
    [Test]
    public async Task A_blocked_event_records_the_interceptor_that_handled_it_and_no_behavior()
    {
        using var scene = Open(out var parent, out var child);
        parent.Intercept<PointerInput>(static (in PointerInput _, ref InputContext context) => context.Handle(), "gate");
        child.Intercept<PointerInput>(static (in PointerInput _, ref InputContext _) => { }, "later");
        child.AddBehavior(new Plain());
        scene.Window.InputRoute.Start();

        scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));

        var (record, steps) = Read(scene.Window);
        await Assert.That(record.IsHandled).IsTrue();
        await Assert.That(steps.Length).IsEqualTo(1);
        await Assert.That(steps[0].Label).IsEqualTo("gate");
        await Assert.That(steps[0].IsHandled).IsTrue();
        await Assert.That(steps[0].Element).IsEqualTo(parent.Id);
    }

    /// <summary>Checks the route of an event nothing handled, and the default labels.</summary>
    [Test]
    public async Task An_unhandled_event_records_every_handler_and_names_them_by_type_when_no_label_is_set()
    {
        using var scene = Open(out var parent, out var child);
        child.Intercept<PointerInput>(static (in PointerInput _, ref InputContext _) => { });
        child.AddBehavior(new Plain());
        parent.AddBehavior(new Plain());
        scene.Window.InputRoute.Start();

        scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));

        var (record, steps) = Read(scene.Window);
        await Assert.That(record.IsHandled).IsFalse();
        await Assert.That(string.Join(",", steps.Select(static step => step.Label))).IsEqualTo("Interceptor<PointerInput>,Plain,Plain");
        await Assert.That(steps.Any(static step => step.IsHandled)).IsFalse();
        await Assert.That(steps[2].Phase).IsEqualTo(InputPhase.Bubble);
    }

    /// <summary>Checks that an event with no handlers anywhere is still recorded, with an empty route.</summary>
    [Test]
    public async Task An_event_with_no_handlers_is_recorded_with_an_empty_route()
    {
        using var scene = Open(out _, out var child);
        scene.Window.InputRoute.Start();

        scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));

        var (record, steps) = Read(scene.Window);
        await Assert.That(record.Target).IsEqualTo(child.Id);
        await Assert.That(steps.Length).IsEqualTo(0);
    }

    /// <summary>Checks that nothing is recorded until recording starts, and after it stops.</summary>
    [Test]
    public async Task Nothing_is_recorded_while_the_log_is_off()
    {
        using var scene = Open(out _, out var child);
        child.AddBehavior(new Plain());
        var log = scene.Window.InputRoute;

        scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));
        log.Start();
        scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));
        log.Stop();
        scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));

        await Assert.That(log.IsRecording).IsFalse();
        await Assert.That(log.EventsRecorded).IsEqualTo(1L);
    }

    /// <summary>Checks that the log keeps the most recent events, oldest first.</summary>
    [Test]
    public async Task The_log_keeps_the_most_recent_events_oldest_first()
    {
        using var scene = Open(out _, out var child);
        child.AddBehavior(new Plain());
        var log = scene.Window.InputRoute;
        log.Start();

        for (var i = 0; i < log.Capacity + 10; i++)
            scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));

        var records = new InputRouteRecord[log.Capacity + 10];
        var count = log.CopyRecent(records);
        var steps = new InputRouteStep[InputRouteLog.MaxStepsPerEvent];
        await Assert.That(count).IsEqualTo(log.Capacity);
        await Assert.That(records[0].Sequence).IsEqualTo(10L);
        await Assert.That(records[count - 1].Sequence).IsEqualTo(log.Capacity + 9L);
        await Assert.That(log.CopySteps(records[count - 1], steps)).IsEqualTo(1);
        await Assert.That(log.CopySteps(new InputRouteRecord(0, 0, InputEventKind.Pointer, default, default, 1, 0, false, 0), steps)).IsEqualTo(0);
    }

    /// <summary>Checks that a record says which frame first presented after the event.</summary>
    [Test]
    public async Task A_record_names_the_frame_that_first_presented_after_the_event()
    {
        using var scene = Open(out _, out var child);
        child.AddBehavior(new Plain());
        scene.Window.InputRoute.Start();

        scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));
        child.Remove();
        scene.RenderFrames();

        var (record, _) = Read(scene.Window);
        scene.Window.Timeline.TryGetLatest(out var frame);
        await Assert.That(record.FramesPresentedBefore).IsEqualTo(1L);
        await Assert.That(record.FrameNumber).IsEqualTo(2L);
        await Assert.That(frame.FrameNumber).IsEqualTo(record.FrameNumber);
        await Assert.That(record.Timestamp).IsGreaterThan(0L);
    }

    /// <summary>Checks that recording allocates nothing once the buffers exist.</summary>
    [Test]
    [NotInParallel]
    public async Task Recording_allocates_nothing()
    {
        using var scene = Open(out var parent, out var child);
        scene.Window.Root.Intercept<PointerInput>(static (in PointerInput _, ref InputContext _) => { });
        parent.AddBehavior(new Plain());
        child.AddBehavior(new Plain());
        scene.Window.InputRoute.Start();
        for (var i = 0; i < 100; i++)
            scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++)
            scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(allocated).IsEqualTo(0L);
        await Assert.That(scene.Window.InputRoute.EventsRecorded).IsEqualTo(1100L);
    }

    /// <summary>Checks that dispatching allocates nothing while the log is off, and does not touch it.</summary>
    [Test]
    [NotInParallel]
    public async Task Dispatching_allocates_nothing_while_the_log_is_off()
    {
        using var scene = Open(out var parent, out var child);
        parent.AddBehavior(new Plain());
        child.AddBehavior(new Plain());
        var log = scene.Window.InputRoute;
        log.Start();
        log.Stop();
        for (var i = 0; i < 100; i++)
            scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++)
            scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(allocated).IsEqualTo(0L);
        await Assert.That(log.EventsRecorded).IsEqualTo(0L);
    }

    /// <summary>Helper: reads the newest record and its steps.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The record and its steps.</returns>
    private static (InputRouteRecord Record, InputRouteStep[] Steps) Read(Window window)
    {
        var records = new InputRouteRecord[4];
        var count = window.InputRoute.CopyRecent(records);
        var steps = new InputRouteStep[InputRouteLog.MaxStepsPerEvent];
        var stepCount = window.InputRoute.CopySteps(records[count - 1], steps);

        return (records[count - 1], steps[..stepCount]);
    }

    /// <summary>Helper: opens a window with a parent and a child.</summary>
    /// <param name="parent">The parent Box, 40 by 40 at the origin.</param>
    /// <param name="child">The child Box, 20 by 20 inside the parent at 10, 10.</param>
    /// <returns>The scene, with its frame presented.</returns>
    private static FakeFontScene Open(out Box parent, out Box child)
    {
        var scene = new FakeFontScene(new RecordingGpuBackend());
        parent = scene.Window.AddBox(new Rect(0f, 0f, 40f, 40f), Color.Black);
        child = parent.AddBox(new Rect(10f, 10f, 20f, 20f), Color.White);
        scene.RenderFrames();

        return scene;
    }

    /// <summary>A Behavior that handles the event when asked.</summary>
    private sealed class Plain : PointerBehavior
    {
        /// <summary>Gets or sets whether the Behavior handles the event.</summary>
        public bool Handles { get; set; }

        /// <inheritdoc/>
        protected override void OnPointer(in PointerInput pointer, ref InputContext context)
        {
            if (Handles)
                context.Handle();
        }
    }
}
