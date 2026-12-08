using Gooey;
using Gooey.Input;
using Gooey.Testing;

/// <summary>Tests that an Input Event goes through Interceptors from the root down to the target, then through Behaviors from the target up to the root.</summary>
public sealed class InputRoutingTests
{
    /// <summary>Checks the order: Interceptors root to target, then Behaviors target to root.</summary>
    [Test]
    public async Task Interceptors_run_root_to_target_and_then_behaviors_run_target_to_root()
    {
        using var scene = Open(out var parent, out var child);
        var log = new List<string>();
        scene.Window.Root.Intercept<PointerInput>(Log(log, "root-intercept"));
        parent.Intercept<PointerInput>(Log(log, "parent-intercept"));
        child.Intercept<PointerInput>(Log(log, "child-intercept"));
        scene.Window.Root.AddBehavior(new Recording(log, "root-behavior"));
        parent.AddBehavior(new Recording(log, "parent-behavior"));
        child.AddBehavior(new Recording(log, "child-behavior"));

        scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));

        await Assert.That(string.Join(",", log)).IsEqualTo("root-intercept,parent-intercept,child-intercept,child-behavior,parent-behavior,root-behavior");
    }

    /// <summary>Checks that an Interceptor that handles an event keeps later Interceptors and every Behavior from seeing it.</summary>
    [Test]
    public async Task An_interceptor_that_handles_an_event_stops_it()
    {
        using var scene = Open(out var parent, out var child);
        var log = new List<string>();
        parent.Intercept<PointerInput>(static (in PointerInput _, ref InputContext context) => context.Handle());
        child.Intercept<PointerInput>(Log(log, "child-intercept"));
        child.AddBehavior(new Recording(log, "child-behavior"));

        scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));

        await Assert.That(log.Count).IsEqualTo(0);
    }

    /// <summary>Checks that a Behavior that handles an event stops it bubbling, and one that does not lets it bubble.</summary>
    [Test]
    public async Task A_behavior_that_handles_an_event_stops_it_bubbling()
    {
        using var scene = Open(out var parent, out var child);
        var log = new List<string>();
        parent.AddBehavior(new Recording(log, "parent"));
        var handler = child.AddBehavior(new Recording(log, "child") { Handles = true });

        scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));
        handler.Handles = false;
        scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));

        await Assert.That(string.Join(",", log)).IsEqualTo("child,child,parent");
    }

    /// <summary>Checks that several Behaviors of one Element run in the order they were added, and that the first to handle stops the rest.</summary>
    [Test]
    public async Task Behaviors_of_one_element_run_in_the_order_they_were_added()
    {
        using var scene = Open(out _, out var child);
        var log = new List<string>();
        child.AddBehavior(new Recording(log, "first"));
        var second = child.AddBehavior(new Recording(log, "second") { Handles = true });
        child.AddBehavior(new Recording(log, "third"));

        scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));
        second.Handles = false;
        scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));

        await Assert.That(string.Join(",", log)).IsEqualTo("first,second,first,second,third");
    }

    /// <summary>Checks the phase, the target and the current Element that a handler is told.</summary>
    [Test]
    public async Task Handlers_are_told_the_phase_the_target_and_the_current_element()
    {
        using var scene = Open(out var parent, out var child);
        var seen = new List<(InputPhase Phase, ElementId Target, ElementId Current)>();
        var behavior = new Spy(seen);
        parent.AddBehavior(behavior);
        child.AddBehavior(new Spy(seen));
        child.Intercept<PointerInput>((in PointerInput _, ref InputContext context) => seen.Add((context.Phase, context.Target, context.Current)));

        scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));

        await Assert.That(seen.Count).IsEqualTo(3);
        await Assert.That(seen[0]).IsEqualTo((InputPhase.Intercept, child.Id, child.Id));
        await Assert.That(seen[1]).IsEqualTo((InputPhase.Target, child.Id, child.Id));
        await Assert.That(seen[2]).IsEqualTo((InputPhase.Bubble, child.Id, parent.Id));
    }

    /// <summary>Checks that an event over empty window area is for the root, so a window-level handler sees it.</summary>
    [Test]
    public async Task An_event_over_empty_area_is_for_the_root()
    {
        using var scene = Open(out _, out _);
        var log = new List<string>();
        scene.Window.Root.AddBehavior(new Recording(log, "root"));

        scene.SendPointer(PointerEventKind.Move, new Point(60f, 45f));
        scene.SendPointer(PointerEventKind.Leave, new Point(12f, 12f));

        await Assert.That(string.Join(",", log)).IsEqualTo("root,root");
    }

    /// <summary>Checks that disposing an Interceptor, removing a Behavior, and removing the Element end them.</summary>
    [Test]
    public async Task Handlers_end_when_disposed_removed_or_when_their_element_is_removed()
    {
        using var scene = Open(out var parent, out var child);
        var log = new List<string>();
        var interceptor = child.Intercept<PointerInput>(Log(log, "interceptor"));
        var removable = child.AddBehavior(new Recording(log, "removable"));
        var onParent = parent.AddBehavior(new Recording(log, "on-parent"));

        interceptor.Dispose();
        var removed = child.RemoveBehavior(removable);
        var removedAgain = child.RemoveBehavior(removable);
        scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));
        parent.Remove();
        scene.RenderFrames();
        scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));

        await Assert.That(removed).IsTrue();
        await Assert.That(removedAgain).IsFalse();
        await Assert.That(removable.IsAttached).IsFalse();
        await Assert.That(onParent.IsAttached).IsFalse();
        await Assert.That(string.Join(",", log)).IsEqualTo("on-parent");
    }

    /// <summary>Checks that a Behavior belongs to one Element.</summary>
    [Test]
    public async Task A_behavior_belongs_to_one_element()
    {
        using var scene = Open(out var parent, out var child);
        var behavior = new Recording([], "one");
        child.AddBehavior(behavior);

        await Assert.That(() => parent.AddBehavior(behavior)).Throws<InvalidOperationException>();
        await Assert.That(behavior.Owner).IsEqualTo(child.Id);
    }

    /// <summary>Checks that Interceptors and Behaviors attached while a Component runs end when it is unmounted.</summary>
    [Test]
    public async Task Handlers_attached_by_a_component_end_when_it_is_unmounted()
    {
        using var scene = Open(out var parent, out _);
        var log = new List<string>();
        var mounted = parent.Mount(
            static (setup, log) =>
            {
                var box = setup.AddBox(new Rect(0f, 0f, 6f, 6f), Color.White);
                box.Intercept<PointerInput>(Log(log, "interceptor"));
                box.AddBehavior(new Recording(log, "behavior"));

                return box;
            },
            log);
        scene.RenderFrames();

        scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));
        var seen = log.Count;
        mounted.Remove();
        scene.RenderFrames();
        scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));

        await Assert.That(seen).IsEqualTo(0);
        await Assert.That(log.Count).IsEqualTo(0);
    }

    /// <summary>Checks that a handler can remove the Element it runs for, and the dispatch ends without a fault.</summary>
    [Test]
    public async Task A_handler_can_remove_its_own_element()
    {
        using var scene = Open(out var parent, out var child);
        var log = new List<string>();
        child.AddBehavior(new Recording(log, "child"));
        parent.AddBehavior(new Recording(log, "parent"));
        child.Intercept<PointerInput>((in PointerInput _, ref InputContext _) => child.Remove());

        scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));

        await Assert.That(string.Join(",", log)).IsEqualTo("parent");
    }

    /// <summary>Checks that dispatching through a deep tree with handlers allocates nothing.</summary>
    [Test]
    [NotInParallel]
    public async Task Dispatching_allocates_nothing()
    {
        using var scene = Open(out var parent, out var child);
        var counting = new Counting();
        scene.Window.Root.Intercept<PointerInput>(static (in PointerInput _, ref InputContext _) => { });
        parent.AddBehavior(counting);
        child.AddBehavior(new Counting());
        for (var i = 0; i < 100; i++)
            scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++)
            scene.SendPointer(PointerEventKind.Move, new Point(12f, 12f));
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(allocated).IsEqualTo(0L);
        await Assert.That(counting.Count).IsEqualTo(1100);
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

    /// <summary>Helper: an Interceptor that writes its name to a log.</summary>
    /// <param name="log">The log.</param>
    /// <param name="name">The name.</param>
    /// <returns>The Interceptor.</returns>
    private static InputInterceptor<PointerInput> Log(List<string> log, string name) => (in PointerInput _, ref InputContext _) => log.Add(name);

    /// <summary>A Behavior that writes its name to a log, and handles the event when asked.</summary>
    /// <param name="log">The log.</param>
    /// <param name="name">The name.</param>
    private sealed class Recording(List<string> log, string name) : PointerBehavior
    {
        /// <summary>Gets or sets whether the Behavior handles the event.</summary>
        public bool Handles { get; set; }

        /// <inheritdoc/>
        protected override void OnPointer(in PointerInput pointer, ref InputContext context)
        {
            log.Add(name);
            if (Handles)
                context.Handle();
        }
    }

    /// <summary>A Behavior that notes the phase and the Elements of each event.</summary>
    /// <param name="seen">What it noted.</param>
    private sealed class Spy(List<(InputPhase Phase, ElementId Target, ElementId Current)> seen) : PointerBehavior
    {
        /// <inheritdoc/>
        protected override void OnPointer(in PointerInput pointer, ref InputContext context) => seen.Add((context.Phase, context.Target, context.Current));
    }

    /// <summary>A Behavior that counts events.</summary>
    private sealed class Counting : PointerBehavior
    {
        /// <summary>Gets the number of events.</summary>
        public int Count { get; private set; }

        /// <inheritdoc/>
        protected override void OnPointer(in PointerInput pointer, ref InputContext context) => Count++;
    }
}
