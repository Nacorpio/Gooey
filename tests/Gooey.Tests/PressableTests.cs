using Gooey;
using Gooey.Commands;
using Gooey.Components;
using Gooey.Input;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests the public Behaviors Pressable, Hoverable and Focusable on a bare Box, through the headless window, so a Component of an app can use them as the Button does.</summary>
public sealed class PressableTests
{
    /// <summary>A point inside the Box of the tests.</summary>
    private static readonly Point _inside = new(20f, 20f);

    /// <summary>A point outside the Box of the tests.</summary>
    private static readonly Point _outside = new(60f, 40f);

    /// <summary>The fill of the Part when idle.</summary>
    private static readonly Color _idle = new(0.9f, 0.9f, 0.9f);

    /// <summary>The fill of the Part when hovered.</summary>
    private static readonly Color _hover = new(0.8f, 0.8f, 0.9f);

    /// <summary>The fill of the Part when pressed.</summary>
    private static readonly Color _pressed = new(0.6f, 0.6f, 0.8f);

    /// <summary>The fill of the Part when it shows the focus ring.</summary>
    private static readonly Color _ring = new(0.1f, 0.4f, 0.9f);

    /// <summary>Checks that Enter on a focused Element invokes it once and does not bubble, and that a held Enter does not repeat the invocation.</summary>
    [Test]
    public async Task Pressing_enter_on_a_focused_pressable_invokes_it_once_and_stops_the_key()
    {
        using var scene = Open(out var box, out var pressable, out _);
        var invoked = Count(pressable);
        var bubbled = 0;
        scene.Window.Root.AddBehavior(new Spy(() => bubbled++));
        box.Focus();

        scene.PressKey(Key.Enter);
        scene.SendKey(Key.Enter, KeyEventKind.Down, isRepeat: true);

        await Assert.That(invoked()).IsEqualTo(1);
        await Assert.That(bubbled).IsEqualTo(0);
    }

    /// <summary>Checks that Space shows Pressed while it is down and invokes the Element when it comes up.</summary>
    [Test]
    public async Task Pressing_space_shows_pressed_and_invokes_on_release()
    {
        using var scene = Open(out var box, out var pressable, out var styler);
        var invoked = Count(pressable);
        box.Focus();

        scene.SendKey(Key.Space);
        var down = (styler.State, invoked(), pressable.IsPressed);
        scene.SendKey(Key.Space, KeyEventKind.Up);

        await Assert.That(down).IsEqualTo((InteractionState.Pressed | InteractionState.Focused | InteractionState.FocusVisible, 0, true));
        await Assert.That(styler.State & InteractionState.Pressed).IsEqualTo(InteractionState.Idle);
        await Assert.That(invoked()).IsEqualTo(1);
        await Assert.That(pressable.IsPressed).IsFalse();
    }

    /// <summary>Checks that losing focus while Space is down ends the press without invoking.</summary>
    [Test]
    public async Task Losing_focus_while_space_is_down_ends_the_press_without_invoking()
    {
        using var scene = Open(out var box, out var pressable, out var styler);
        var invoked = Count(pressable);
        box.Focus();
        scene.SendKey(Key.Space);

        scene.Window.ClearFocus();
        scene.SendKey(Key.Space, KeyEventKind.Up);

        await Assert.That(invoked()).IsEqualTo(0);
        await Assert.That(styler.State).IsEqualTo(InteractionState.Idle);
    }

    /// <summary>Checks that a key that was typed into a focused Element inside the pressable Element does not invoke it.</summary>
    [Test]
    public async Task A_key_for_a_child_of_the_pressable_element_does_not_invoke_it()
    {
        using var scene = Open(out var box, out var pressable, out _);
        var invoked = Count(pressable);
        var child = box.AddBox(new Rect(0f, 0f, 10f, 10f), Color.White);
        child.IsFocusable = true;
        child.Focus();

        scene.PressKey(Key.Enter);

        await Assert.That(invoked()).IsEqualTo(0);
    }

    /// <summary>Checks that a press and release of the pointer over the Element shows Pressed meanwhile and invokes it once.</summary>
    [Test]
    public async Task A_pointer_press_and_release_over_the_element_invokes_it()
    {
        using var scene = Open(out _, out var pressable, out var styler);
        var invoked = Count(pressable);

        scene.SendPointer(PointerEventKind.Move, _inside);
        scene.SendPointer(PointerEventKind.Press, _inside);
        var down = (styler.State, invoked());
        scene.SendPointer(PointerEventKind.Release, _inside);

        await Assert.That(down).IsEqualTo((InteractionState.Pressed | InteractionState.Focused, 0));
        await Assert.That(invoked()).IsEqualTo(1);
        await Assert.That(styler.State & InteractionState.Pressed).IsEqualTo(InteractionState.Idle);
    }

    /// <summary>Checks that moving the mouse off the Element while pressed clears Pressed and releasing there does not invoke, and that moving back sets Pressed again.</summary>
    [Test]
    public async Task Releasing_the_mouse_away_from_the_element_does_not_invoke_it()
    {
        using var scene = Open(out _, out var pressable, out var styler);
        var invoked = Count(pressable);
        scene.SendPointer(PointerEventKind.Move, _inside);
        scene.SendPointer(PointerEventKind.Press, _inside);

        scene.SendPointer(PointerEventKind.Move, _outside);
        var away = styler.State & InteractionState.Pressed;
        scene.SendPointer(PointerEventKind.Move, _inside);
        var back = styler.State & InteractionState.Pressed;
        scene.SendPointer(PointerEventKind.Move, _outside);
        scene.SendPointer(PointerEventKind.Release, _outside);

        await Assert.That(away).IsEqualTo(InteractionState.Idle);
        await Assert.That(back).IsEqualTo(InteractionState.Pressed);
        await Assert.That(invoked()).IsEqualTo(0);
        await Assert.That(pressable.IsPressed).IsFalse();
    }

    /// <summary>Checks that a touch press and release invokes the Element, and that touch sets Pressed and never Hover.</summary>
    [Test]
    public async Task A_touch_press_and_release_invokes_the_element_without_hover()
    {
        using var scene = Open(out _, out var pressable, out var styler);
        var invoked = Count(pressable);

        scene.SendPointer(PointerEventKind.Press, _inside, device: PointerDevice.Touch, pointerId: 3);
        var down = styler.State;
        scene.SendPointer(PointerEventKind.Release, _inside, device: PointerDevice.Touch, pointerId: 3);

        await Assert.That(down & InteractionState.Hover).IsEqualTo(InteractionState.Idle);
        await Assert.That(down & InteractionState.Pressed).IsEqualTo(InteractionState.Pressed);
        await Assert.That(invoked()).IsEqualTo(1);
    }

    /// <summary>Checks that a disabled Element ignores the pointer and the keys, shows Disabled, and reports it in its Automation state.</summary>
    [Test]
    public async Task A_disabled_pressable_ignores_the_pointer_and_the_keys()
    {
        using var scene = Open(out var box, out var pressable, out var styler);
        var invoked = Count(pressable);
        box.Focus();
        box.IsEnabled = false;

        scene.SendPointer(PointerEventKind.Move, _inside);
        scene.SendPointer(PointerEventKind.Press, _inside);
        scene.SendPointer(PointerEventKind.Release, _inside);
        scene.PressKey(Key.Enter);
        var invokedByCode = pressable.Invoke();

        await Assert.That(invoked()).IsEqualTo(0);
        await Assert.That(invokedByCode).IsFalse();
        await Assert.That(styler.State).IsEqualTo(InteractionState.Disabled);
        await Assert.That(pressable.Automation.States).IsEqualTo(AutomationStates.Disabled);
    }

    /// <summary>Checks that the Behavior declares its role, name and state as data.</summary>
    [Test]
    public async Task A_pressable_declares_its_role_name_and_state_as_data()
    {
        using var scene = Open(out var box, out var pressable, out _);
        pressable.Name = "Open project";
        box.Focus();

        scene.SendKey(Key.Space);

        await Assert.That(pressable.Automation).IsEqualTo(new AutomationDeclaration(AutomationRole.Button, "Open project", AutomationStates.Pressed | AutomationStates.Focused));
    }

    /// <summary>Checks that Hoverable sets Hover while the mouse is over the Element, tells subscribers, ignores touch and clears Hover when the Element is disabled.</summary>
    [Test]
    public async Task A_hoverable_follows_the_mouse_and_ignores_touch()
    {
        using var scene = Open(out var box, out _, out var styler);
        var hoverable = box.AddHoverable(styler);
        var entered = 0;
        var exited = 0;
        hoverable.Entered += () => entered++;
        hoverable.Exited += () => exited++;

        scene.SendPointer(PointerEventKind.Move, _inside);
        var over = (hoverable.IsHovered, styler.State & InteractionState.Hover);
        scene.SendPointer(PointerEventKind.Move, _outside);
        var gone = (hoverable.IsHovered, styler.State & InteractionState.Hover);
        scene.SendPointer(PointerEventKind.Press, _inside, device: PointerDevice.Touch, pointerId: 4);
        scene.SendPointer(PointerEventKind.Release, _inside, device: PointerDevice.Touch, pointerId: 4);
        scene.SendPointer(PointerEventKind.Move, _inside);
        box.IsEnabled = false;

        await Assert.That(over).IsEqualTo((true, InteractionState.Hover));
        await Assert.That(gone).IsEqualTo((false, InteractionState.Idle));
        await Assert.That((entered, exited)).IsEqualTo((2, 2));
        await Assert.That(hoverable.IsHovered).IsFalse();
        await Assert.That(styler.State).IsEqualTo(InteractionState.Disabled);
    }

    /// <summary>Checks that the Focused state is set by any focus and the FocusVisible state only after the keyboard was used, so the ring is a Part that fills in FocusVisible.</summary>
    [Test]
    public async Task The_focus_ring_shows_only_after_keyboard_navigation()
    {
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu);
        var part = PartStyle.Create("Test.Ring")
            .WithFill(new TokenRegistry().Declare("color.idle", _idle, "Idle."))
            .WithFill(InteractionState.FocusVisible, new TokenRegistry().Declare("color.ring", _ring, "Ring."));
        Box box = default;
        PartStyler? styler = null;
        scene.Window.Mount(
            (setup, _) =>
            {
                box = setup.AddBox(new Rect(0f, 0f, 40f, 30f), Color.Black);
                styler = setup.Style(box, part);
                box.AddPressable(styler);
                box.AddBehavior(new Focusable(styler));

                return box;
            },
            0);
        scene.RenderFrames();

        scene.SendPointer(PointerEventKind.Press, _inside);
        scene.SendPointer(PointerEventKind.Release, _inside);
        var afterClick = styler!.State;
        scene.Window.ClearFocus();
        scene.PressKey(Key.Tab);
        var afterTab = styler.State;
        scene.SendPointer(PointerEventKind.Press, _inside);
        var afterSecondClick = styler.State;

        await Assert.That(afterClick & (InteractionState.Focused | InteractionState.FocusVisible)).IsEqualTo(InteractionState.Focused);
        await Assert.That(afterTab & (InteractionState.Focused | InteractionState.FocusVisible)).IsEqualTo(InteractionState.Focused | InteractionState.FocusVisible);
        await Assert.That(afterSecondClick & InteractionState.FocusVisible).IsEqualTo(InteractionState.Idle);
    }

    /// <summary>Helper: opens a window with a pressable Box of 40 by 30 pixels that has a Styler.</summary>
    /// <param name="box">The Box.</param>
    /// <param name="pressable">The Behavior.</param>
    /// <param name="styler">The Styler of the Box.</param>
    /// <returns>The scene.</returns>
    private static FakeFontScene Open(out Box box, out Pressable pressable, out PartStyler styler)
    {
        var scene = new FakeFontScene(new RecordingGpuBackend());
        var registry = new TokenRegistry();
        var part = PartStyle.Create("Test.Pressable")
            .WithFill(registry.Declare("color.idle", _idle, "Idle."))
            .WithFill(InteractionState.Hover, registry.Declare("color.hover", _hover, "Hover."))
            .WithFill(InteractionState.Pressed, registry.Declare("color.pressed", _pressed, "Pressed."));
        Box made = default;
        PartStyler? madeStyler = null;
        Pressable? madePressable = null;
        scene.Window.Mount(
            (setup, _) =>
            {
                made = setup.AddBox(new Rect(0f, 0f, 40f, 30f), Color.Black);
                madeStyler = setup.Style(made, part);
                madePressable = made.AddPressable(madeStyler);
                made.AddBehavior(new Focusable(madeStyler));

                return made;
            },
            0);
        scene.RenderFrames();
        (box, pressable, styler) = (made, madePressable!, madeStyler!);

        return scene;
    }

    /// <summary>Helper: counts the invocations of a Behavior.</summary>
    /// <param name="pressable">The Behavior.</param>
    /// <returns>A function that reads the count.</returns>
    private static Func<int> Count(Pressable pressable)
    {
        var count = 0;
        pressable.Invoked += () => count++;

        return () => count;
    }

    /// <summary>A Behavior that counts the keys that reach it.</summary>
    /// <param name="onKey">What runs for each key.</param>
    private sealed class Spy(Action onKey) : KeyBehavior
    {
        /// <inheritdoc/>
        protected override void OnKey(in KeyInput key, ref InputContext context) => onKey();
    }
}
