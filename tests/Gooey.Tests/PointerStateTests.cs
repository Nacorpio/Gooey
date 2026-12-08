using Gooey;
using Gooey.Input;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that a Behavior sets Hover and Pressed on a Styler from pointer reports, and that the Element is drawn in the Style of each state.</summary>
public sealed class PointerStateTests
{
    /// <summary>The fill of an idle Part.</summary>
    private static readonly Color _idle = new(0.9f, 0.9f, 0.9f);

    /// <summary>The fill of a hovered Part.</summary>
    private static readonly Color _hover = new(0.8f, 0.8f, 0.9f);

    /// <summary>The fill of a pressed Part.</summary>
    private static readonly Color _pressed = new(0.6f, 0.6f, 0.8f);

    /// <summary>The fill of a disabled Part.</summary>
    private static readonly Color _disabled = new(0.5f, 0.5f, 0.5f);

    /// <summary>A point over the first button.</summary>
    private static readonly Point _overFirst = new(5f, 5f);

    /// <summary>A point over the second button.</summary>
    private static readonly Point _overSecond = new(35f, 5f);

    /// <summary>A point over neither button.</summary>
    private static readonly Point _overNothing = new(5f, 40f);

    /// <summary>Checks the quads drawn for idle, hover, pressed, released and disabled.</summary>
    [Test]
    public async Task A_button_is_drawn_idle_hovered_pressed_and_disabled()
    {
        using var scene = Open(out var gpu, out var first, out var second);

        var idle = Fills(gpu);
        scene.SendPointer(PointerEventKind.Move, _overFirst);
        scene.RenderFrames();
        var hover = Fills(gpu);
        scene.SendPointer(PointerEventKind.Press, _overFirst);
        scene.RenderFrames();
        var pressed = Fills(gpu);
        scene.SendPointer(PointerEventKind.Release, _overFirst);
        scene.RenderFrames();
        var released = Fills(gpu);
        scene.SendPointer(PointerEventKind.Move, _overNothing);
        scene.RenderFrames();
        var left = Fills(gpu);
        second.Set(InteractionState.Disabled, true);
        scene.SendPointer(PointerEventKind.Move, _overSecond);
        scene.SendPointer(PointerEventKind.Press, _overSecond);
        scene.RenderFrames();
        var disabled = Fills(gpu);

        await Assert.That(idle).IsEqualTo(Name(_idle, _idle));
        await Assert.That(hover).IsEqualTo(Name(_hover, _idle));
        await Assert.That(pressed).IsEqualTo(Name(_pressed, _idle));
        await Assert.That(released).IsEqualTo(Name(_hover, _idle));
        await Assert.That(left).IsEqualTo(Name(_idle, _idle));
        await Assert.That(disabled).IsEqualTo(Name(_idle, _disabled));
        await Assert.That(first.State).IsEqualTo(InteractionState.Idle);
        await Assert.That(second.State).IsEqualTo(InteractionState.Disabled);
    }

    /// <summary>Checks that moving from one Element to another clears Hover on the first and sets it on the second, and that leaving the window clears it.</summary>
    [Test]
    public async Task Moving_to_another_element_tells_the_first_it_was_left()
    {
        using var scene = Open(out _, out var first, out var second);

        scene.SendPointer(PointerEventKind.Move, _overFirst);
        var onFirst = (first.State, second.State);
        scene.SendPointer(PointerEventKind.Move, _overSecond);
        var onSecond = (first.State, second.State);
        scene.SendPointer(PointerEventKind.Move, _overNothing);
        var onNothing = (first.State, second.State);
        scene.SendPointer(PointerEventKind.Move, _overFirst);
        scene.SendPointer(PointerEventKind.Leave, _overFirst);
        var gone = (first.State, second.State);

        await Assert.That(onFirst).IsEqualTo((InteractionState.Hover, InteractionState.Idle));
        await Assert.That(onSecond).IsEqualTo((InteractionState.Idle, InteractionState.Hover));
        await Assert.That(onNothing).IsEqualTo((InteractionState.Idle, InteractionState.Idle));
        await Assert.That(gone).IsEqualTo((InteractionState.Idle, InteractionState.Idle));
    }

    /// <summary>Checks that an Element is hovered while the pointer is over one of its descendants, and a Behavior is told of each enter and exit once.</summary>
    [Test]
    public async Task An_element_is_hovered_while_the_pointer_is_over_a_descendant()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        var parent = scene.Window.AddBox(new Rect(0f, 0f, 40f, 40f), Color.Black);
        var child = parent.AddBox(new Rect(10f, 10f, 20f, 20f), Color.White);
        var log = new List<string>();
        parent.AddBehavior(new Tracking(log, "parent"));
        child.AddBehavior(new Tracking(log, "child"));
        scene.RenderFrames();

        scene.SendPointer(PointerEventKind.Move, new Point(5f, 5f));
        scene.SendPointer(PointerEventKind.Move, new Point(15f, 15f));
        scene.SendPointer(PointerEventKind.Move, new Point(16f, 16f));
        scene.SendPointer(PointerEventKind.Move, new Point(5f, 5f));
        scene.SendPointer(PointerEventKind.Move, new Point(60f, 45f));

        await Assert.That(string.Join(",", log)).IsEqualTo("enter parent,enter child,exit child,exit parent");
    }

    /// <summary>Checks that the press ends on the Element when the pointer left it, and that the Element is not hovered while it is away.</summary>
    [Test]
    public async Task A_press_ends_on_the_element_even_when_the_pointer_left()
    {
        using var scene = Open(out _, out var first, out var second);

        scene.SendPointer(PointerEventKind.Move, _overFirst);
        scene.SendPointer(PointerEventKind.Press, _overFirst);
        scene.SendPointer(PointerEventKind.Move, _overSecond);
        var away = (first.State, second.State, scene.Window.CapturedElement is not null);
        scene.SendPointer(PointerEventKind.Release, _overSecond);
        var released = (first.State, second.State, scene.Window.CapturedElement is not null);

        await Assert.That(away).IsEqualTo((InteractionState.Pressed, InteractionState.Idle, true));
        await Assert.That(released).IsEqualTo((InteractionState.Idle, InteractionState.Hover, false));
    }

    /// <summary>Checks that an Element whose capture is lost is told with a cancel and clears Pressed, as when the window is deactivated.</summary>
    [Test]
    public async Task An_element_is_told_when_it_loses_the_pointer()
    {
        using var scene = Open(out _, out var first, out _);
        scene.SendPointer(PointerEventKind.Press, _overFirst);
        var pressed = first.State & InteractionState.Pressed;

        scene.Window.CancelPointerCapture();
        scene.SendPointer(PointerEventKind.Release, _overFirst);

        await Assert.That(pressed).IsEqualTo(InteractionState.Pressed);
        await Assert.That(first.State).IsEqualTo(InteractionState.Hover);
        await Assert.That(scene.Window.CapturedElement).IsNull();
    }

    /// <summary>Checks that input cancelled by the system clears Pressed.</summary>
    [Test]
    public async Task A_cancel_from_the_system_ends_the_press()
    {
        using var scene = Open(out _, out var first, out _);
        scene.SendPointer(PointerEventKind.Press, _overFirst);

        scene.SendPointer(PointerEventKind.Cancel, _overSecond);

        await Assert.That(first.State).IsEqualTo(InteractionState.Idle);
        await Assert.That(scene.Window.CapturedElement).IsNull();
    }

    /// <summary>Checks that touch and pen set Pressed and never Hover, and that a mouse hovers afterwards as usual.</summary>
    [Test]
    [Arguments(PointerDevice.Touch)]
    [Arguments(PointerDevice.Pen)]
    public async Task Touch_and_pen_set_pressed_only(PointerDevice device)
    {
        using var scene = Open(out _, out var first, out _);

        scene.SendPointer(PointerEventKind.Move, _overFirst, device: device);
        var moved = first.State;
        scene.SendPointer(PointerEventKind.Press, _overFirst, device: device);
        var pressed = first.State;
        scene.SendPointer(PointerEventKind.Release, _overFirst, device: device);
        var released = first.State;
        scene.SendPointer(PointerEventKind.Move, _overFirst);

        await Assert.That(moved).IsEqualTo(InteractionState.Idle);
        await Assert.That(pressed).IsEqualTo(InteractionState.Pressed);
        await Assert.That(released).IsEqualTo(InteractionState.Idle);
        await Assert.That(first.State).IsEqualTo(InteractionState.Hover);
    }

    /// <summary>Checks that a disabled Element sets neither state and does not take the pointer, and reacts again when enabled.</summary>
    [Test]
    public async Task A_disabled_element_reacts_to_nothing()
    {
        using var scene = Open(out _, out var first, out _);
        first.Set(InteractionState.Disabled, true);

        scene.SendPointer(PointerEventKind.Move, _overFirst);
        scene.SendPointer(PointerEventKind.Press, _overFirst);
        var disabled = first.State;
        var held = scene.Window.CapturedElement;
        scene.SendPointer(PointerEventKind.Release, _overFirst);
        first.Set(InteractionState.Disabled, false);
        scene.SendPointer(PointerEventKind.Move, _overNothing);
        scene.SendPointer(PointerEventKind.Move, _overFirst);

        await Assert.That(disabled).IsEqualTo(InteractionState.Disabled);
        await Assert.That(held).IsNull();
        await Assert.That(first.State).IsEqualTo(InteractionState.Hover);
    }

    /// <summary>Checks that a change of state records a cause that names the state and the Element, and that moving within the Element records none.</summary>
    [Test]
    public async Task A_change_of_state_records_a_cause_and_no_change_records_none()
    {
        using var scene = Open(out _, out var first, out _);
        scene.SendPointer(PointerEventKind.Move, _overNothing);
        using var log = InvalidationCauseLog.Start(4096);

        scene.SendPointer(PointerEventKind.Move, _overFirst);
        scene.SendPointer(PointerEventKind.Move, new Point(6f, 6f));
        scene.SendPointer(PointerEventKind.Move, new Point(7f, 7f));
        var hover = Causes(log, scene.Window).Count;
        scene.SendPointer(PointerEventKind.Press, _overFirst);
        scene.SendPointer(PointerEventKind.Release, _overFirst);
        var all = Causes(log, scene.Window);

        await Assert.That(hover).IsEqualTo(1);
        await Assert.That(all.Count).IsEqualTo(3);
        await Assert.That(all.All(static cause => cause.Element != default)).IsTrue();
        await Assert.That(first.State).IsEqualTo(InteractionState.Hover);
    }

    /// <summary>Checks that moving the pointer over 5,000 Elements that have this Behavior allocates nothing and is fast.</summary>
    [Test]
    [NotInParallel]
    public async Task Moving_over_five_thousand_elements_allocates_nothing()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        var tokens = new Tokens();
        scene.Window.Mount(
            (setup, _) =>
            {
                var root = setup.AddBox(new Rect(0f, 0f, 64f, 48f), Color.Black);
                for (var i = 0; i < 5000; i++)
                {
                    var cell = root.AddBox(new Rect(i % 64, (i / 64) % 48, 1f, 1f), Color.White);
                    cell.AddBehavior(new PointerStateBehavior(setup.Style(cell, tokens.Button)));
                }

                return root;
            },
            0);
        scene.RenderFrames();
        for (var i = 0; i < 200; i++)
            scene.SendPointer(PointerEventKind.Move, new Point(i % 64, (i / 64) % 48));

        var before = GC.GetAllocatedBytesForCurrentThread();
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        for (var i = 0; i < 3000; i++)
            scene.SendPointer(PointerEventKind.Move, new Point(i % 64, (i / 64) % 48));
        var elapsed = System.Diagnostics.Stopwatch.GetElapsedTime(started);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(allocated).IsEqualTo(0L);
        await Assert.That(elapsed / 3000).IsLessThan(TimeSpan.FromMilliseconds(4));
    }

    /// <summary>Helper: opens a window with two buttons side by side, each with the Behavior.</summary>
    /// <param name="gpu">The backend that records the frames.</param>
    /// <param name="first">The Styler of the first button.</param>
    /// <param name="second">The Styler of the second button.</param>
    /// <returns>The scene, with its frame presented.</returns>
    private static FakeFontScene Open(out RecordingGpuBackend gpu, out PartStyler first, out PartStyler second)
    {
        gpu = new RecordingGpuBackend();
        var scene = new FakeFontScene(gpu);
        var tokens = new Tokens();
        PartStyler? one = null;
        PartStyler? two = null;
        scene.Window.Mount(
            (setup, _) =>
            {
                var root = setup.AddBox(new Rect(0f, 0f, 64f, 48f), new Color(0f, 0f, 0f, 0f));
                var a = root.AddBox(new Rect(0f, 0f, 20f, 20f), Color.Black);
                var b = root.AddBox(new Rect(30f, 0f, 20f, 20f), Color.Black);
                one = setup.Style(a, tokens.Button);
                two = setup.Style(b, tokens.Button);
                a.AddBehavior(new PointerStateBehavior(one));
                b.AddBehavior(new PointerStateBehavior(two));

                return root;
            },
            0);
        scene.RenderFrames();
        (first, second) = (one!, two!);

        return scene;
    }

    /// <summary>Helper: the causes that concern a state change in a window.</summary>
    /// <param name="log">The log.</param>
    /// <param name="window">The window.</param>
    /// <returns>The causes.</returns>
    private static List<InvalidationCause> Causes(InvalidationCauseLog log, Window window) =>
        [.. log.ToArray().Where(cause => cause.WindowId == window.Id && cause.Reason == InvalidationReason.InteractionStateChanged)];

    /// <summary>Helper: names the colors of the last draw list in the order they are drawn, without the window background.</summary>
    /// <param name="gpu">The backend that recorded the frame.</param>
    /// <returns>The names, separated by spaces.</returns>
    private static string Fills(RecordingGpuBackend gpu) => Name(gpu.LastFrame.Quads.ToArray().Select(static quad => quad.Color).Where(static color => color.A > 0f).ToArray());

    /// <summary>Helper: names colors.</summary>
    /// <param name="colors">The colors.</param>
    /// <returns>The names, separated by spaces.</returns>
    private static string Name(params Color[] colors) => string.Join(' ', colors.Select(static color => $"({color.R},{color.G},{color.B})"));

    /// <summary>A Behavior that writes when the pointer enters and leaves.</summary>
    /// <param name="log">The log.</param>
    /// <param name="name">The name.</param>
    private sealed class Tracking(List<string> log, string name) : PointerBehavior
    {
        /// <inheritdoc/>
        public override void OnPointerEnter(in PointerInput pointer) => log.Add("enter " + name);

        /// <inheritdoc/>
        public override void OnPointerExit(in PointerInput pointer) => log.Add("exit " + name);

        /// <inheritdoc/>
        protected override void OnPointer(in PointerInput pointer, ref InputContext context)
        {
        }
    }

    /// <summary>Helper: the Tokens and the Part Style of a Button-like Part.</summary>
    private sealed class Tokens
    {
        /// <summary>Creates the Tokens and the Part Style.</summary>
        public Tokens()
        {
            var registry = new TokenRegistry();
            var surface = registry.Declare("color.surface", _idle, "The surface.");
            var hover = registry.Declare("color.surface-hover", _hover, "The hovered surface.");
            var pressed = registry.Declare("color.surface-pressed", _pressed, "The pressed surface.");
            var disabled = registry.Declare("color.surface-disabled", _disabled, "The disabled surface.");
            Button = PartStyle.Create("Button.Root")
                .WithFill(surface)
                .WithFill(InteractionState.Hover, hover)
                .WithFill(InteractionState.Pressed, pressed)
                .WithFill(InteractionState.Disabled, disabled);
        }

        /// <summary>Gets the Part Style.</summary>
        public PartStyle Button { get; }
    }
}
