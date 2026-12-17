using Gooey;
using Gooey.Commands;
using Gooey.Input;
using Gooey.Testing;

/// <summary>Tests that Tab and the arrow keys move focus in a predictable order, that focus scopes group and trap it, and that focus shows and dims with the keyboard and the window.</summary>
public sealed class FocusNavigationTests
{
    /// <summary>Checks that Tab and Shift+Tab move through the focusable Elements in tree order and wrap around.</summary>
    [Test]
    public async Task Tab_and_shift_tab_move_through_focusable_elements_in_tree_order_and_wrap()
    {
        using var scene = Open(out var row);
        var (a, b, c) = (Focusable(row, 0f), Focusable(row, 10f), Focusable(row, 20f));
        var visited = new List<ElementId?>();

        scene.PressKey(Key.Tab);
        visited.Add(scene.Window.FocusedElement?.Id);
        scene.PressKey(Key.Tab);
        visited.Add(scene.Window.FocusedElement?.Id);
        scene.PressKey(Key.Tab);
        visited.Add(scene.Window.FocusedElement?.Id);
        scene.PressKey(Key.Tab);
        visited.Add(scene.Window.FocusedElement?.Id);
        scene.PressKey(Key.Tab, KeyModifiers.Shift);
        visited.Add(scene.Window.FocusedElement?.Id);
        scene.PressKey(Key.Tab, KeyModifiers.Shift);
        visited.Add(scene.Window.FocusedElement?.Id);

        await Assert.That(Join(visited)).IsEqualTo(Join(new ElementId?[] { a.Id, b.Id, c.Id, a.Id, c.Id, b.Id }));
    }

    /// <summary>Checks that an explicit focus order puts an Element before or after the Elements that keep tree order.</summary>
    [Test]
    public async Task An_explicit_focus_order_overrides_tree_order()
    {
        using var scene = Open(out var row);
        var (a, b, c) = (Focusable(row, 0f), Focusable(row, 10f), Focusable(row, 20f));
        a.FocusOrder = 1;
        c.FocusOrder = -1;
        var visited = new List<ElementId?>();

        for (var i = 0; i < 3; i++)
        {
            scene.PressKey(Key.Tab);
            visited.Add(scene.Window.FocusedElement?.Id);
        }

        await Assert.That(Join(visited)).IsEqualTo(Join(new ElementId?[] { c.Id, b.Id, a.Id }));
    }

    /// <summary>Checks that Elements that are not focusable, are disabled or are inside a disabled Element are not stops.</summary>
    [Test]
    public async Task Elements_that_are_not_focusable_or_are_disabled_are_skipped()
    {
        using var scene = Open(out var row);
        var first = Focusable(row, 0f);
        var disabled = Focusable(row, 5f);
        var plain = row.AddBox(new Rect(10f, 0f, 4f, 4f), Color.White);
        var container = row.AddBox(new Rect(15f, 0f, 10f, 4f), Color.White);
        var inside = Focusable(container, 0f);
        var last = Focusable(row, 30f);
        disabled.IsEnabled = false;
        container.IsEnabled = false;
        var visited = new List<ElementId?>();

        for (var i = 0; i < 3; i++)
        {
            scene.PressKey(Key.Tab);
            visited.Add(scene.Window.FocusedElement?.Id);
        }

        await Assert.That(Join(visited)).IsEqualTo(Join(new ElementId?[] { first.Id, last.Id, first.Id }));
        await Assert.That(plain.IsFocusable).IsFalse();
        await Assert.That(inside.Focus()).IsFalse();
    }

    /// <summary>Checks that a focus scope of kind group is one stop of the Tab order, entered at the Element that had focus last, and that the arrow keys move inside it.</summary>
    [Test]
    public async Task A_group_is_one_tab_stop_and_the_arrow_keys_move_inside_it()
    {
        using var scene = Open(out var row);
        var before = Focusable(row, 0f);
        var toolbar = row.AddBox(new Rect(10f, 0f, 30f, 4f), Color.White);
        toolbar.FocusScope = FocusScopeKind.Group;
        var (one, two, three) = (Focusable(toolbar, 0f), Focusable(toolbar, 10f), Focusable(toolbar, 20f));
        var after = Focusable(row, 50f);
        var visited = new List<ElementId?>();

        scene.PressKey(Key.Tab);
        scene.PressKey(Key.Tab);
        visited.Add(scene.Window.FocusedElement?.Id);
        scene.PressKey(Key.Right);
        scene.PressKey(Key.Right);
        visited.Add(scene.Window.FocusedElement?.Id);
        scene.PressKey(Key.Right);
        visited.Add(scene.Window.FocusedElement?.Id);
        scene.PressKey(Key.Home);
        visited.Add(scene.Window.FocusedElement?.Id);
        scene.PressKey(Key.End);
        visited.Add(scene.Window.FocusedElement?.Id);
        scene.PressKey(Key.Left);
        visited.Add(scene.Window.FocusedElement?.Id);
        scene.PressKey(Key.Tab);
        visited.Add(scene.Window.FocusedElement?.Id);
        scene.PressKey(Key.Tab, KeyModifiers.Shift);
        visited.Add(scene.Window.FocusedElement?.Id);
        scene.PressKey(Key.Tab, KeyModifiers.Shift);
        visited.Add(scene.Window.FocusedElement?.Id);

        await Assert.That(Join(visited)).IsEqualTo(Join(new ElementId?[] { one.Id, three.Id, three.Id, one.Id, three.Id, two.Id, after.Id, two.Id, before.Id }));
    }

    /// <summary>Checks that a trap keeps Tab inside it and wraps there, and that focus returns to the Element that had it when the trap ends.</summary>
    [Test]
    public async Task A_trap_keeps_tab_inside_and_returns_focus_when_it_ends()
    {
        using var scene = Open(out var row);
        var opener = Focusable(row, 0f);
        var dialog = row.AddBox(new Rect(10f, 0f, 30f, 4f), Color.White);
        var (ok, cancel) = (Focusable(dialog, 0f), Focusable(dialog, 10f));
        var outside = Focusable(row, 50f);
        opener.Focus();
        var visited = new List<ElementId?>();

        dialog.FocusScope = FocusScopeKind.Trap;
        visited.Add(scene.Window.FocusedElement?.Id);
        scene.PressKey(Key.Tab);
        visited.Add(scene.Window.FocusedElement?.Id);
        scene.PressKey(Key.Tab);
        visited.Add(scene.Window.FocusedElement?.Id);
        scene.PressKey(Key.Tab, KeyModifiers.Shift);
        visited.Add(scene.Window.FocusedElement?.Id);
        dialog.FocusScope = FocusScopeKind.None;
        visited.Add(scene.Window.FocusedElement?.Id);

        await Assert.That(Join(visited)).IsEqualTo(Join(new ElementId?[] { ok.Id, cancel.Id, ok.Id, cancel.Id, opener.Id }));
        await Assert.That(outside.IsFocused).IsFalse();
    }

    /// <summary>Checks that removing a trap with the focused Element inside returns focus to the Element that had it, and that ending a trap does not pull back a user who moved on.</summary>
    [Test]
    public async Task Removing_a_trap_returns_focus_but_a_trap_that_ends_after_focus_left_does_not()
    {
        using var scene = Open(out var row);
        var opener = Focusable(row, 0f);
        var dialog = row.AddBox(new Rect(10f, 0f, 30f, 4f), Color.White);
        Focusable(dialog, 0f);
        var other = Focusable(row, 50f);
        opener.Focus();
        dialog.FocusScope = FocusScopeKind.Trap;
        var insideTrap = scene.Window.FocusedElement is not null && scene.Window.FocusedElement.Value.Id != opener.Id;
        var changes = new List<(bool Previous, bool Current)>();
        scene.Window.FocusChanged += (Window _, in FocusChange change) => changes.Add((change.Previous is not null, change.Current is not null));

        dialog.Remove();
        var afterRemoval = scene.Window.FocusedElement?.Id;
        var second = row.AddBox(new Rect(10f, 0f, 30f, 4f), Color.White);
        Focusable(second, 0f);
        other.Focus();
        second.FocusScope = FocusScopeKind.Trap;
        other.Focus();
        second.FocusScope = FocusScopeKind.None;

        await Assert.That(insideTrap).IsTrue();
        await Assert.That(afterRemoval).IsEqualTo(opener.Id);
        await Assert.That(changes[0]).IsEqualTo((true, false));
        await Assert.That(changes[1]).IsEqualTo((false, true));
        await Assert.That(scene.Window.FocusedElement?.Id).IsEqualTo(other.Id);
    }

    /// <summary>Checks that focus can be set from code, and that an Element asks for focus when it is mounted, once.</summary>
    [Test]
    public async Task An_element_can_ask_for_focus_when_it_is_mounted()
    {
        using var scene = Open(out var row);
        var first = Focusable(row, 0f);
        var asking = row.AddBox(new Rect(10f, 0f, 4f, 4f), Color.White);
        first.Focus();

        asking.FocusOnMount = true;
        var beforeFocusable = first.IsFocused;
        asking.IsFocusable = true;
        var took = asking.IsFocused;
        first.Focus();
        asking.IsEnabled = false;
        asking.IsEnabled = true;

        await Assert.That(beforeFocusable).IsTrue();
        await Assert.That(took).IsTrue();
        await Assert.That(asking.FocusOnMount).IsFalse();
        await Assert.That(first.IsFocused).IsTrue();
    }

    /// <summary>Checks that the focus ring shows after the keyboard and not after a pointer press, except on an Element that takes text.</summary>
    [Test]
    public async Task The_focus_ring_shows_after_the_keyboard_and_not_after_a_pointer_press_except_on_text()
    {
        using var scene = Open(out var row);
        var button = Focusable(row, 0f);
        var field = Focusable(row, 10f);
        field.AcceptsText = true;
        scene.RenderFrames();

        scene.SendPointer(PointerEventKind.Press, new Point(1f, 1f));
        var afterPress = (scene.Window.FocusedElement?.Id == button.Id, scene.Window.IsFocusVisible);
        scene.SendPointer(PointerEventKind.Release, new Point(1f, 1f));
        scene.PressKey(Key.Tab);
        var afterTab = (scene.Window.FocusedElement?.Id == field.Id, scene.Window.IsFocusVisible);
        scene.SendPointer(PointerEventKind.Press, new Point(1f, 1f));
        scene.SendPointer(PointerEventKind.Release, new Point(1f, 1f));
        scene.SendPointer(PointerEventKind.Press, new Point(11f, 1f));
        var textAfterPress = (scene.Window.FocusedElement?.Id == field.Id, scene.Window.IsFocusVisible);

        await Assert.That(afterPress).IsEqualTo((true, false));
        await Assert.That(afterTab).IsEqualTo((true, true));
        await Assert.That(textAfterPress).IsEqualTo((true, true));
    }

    /// <summary>Checks that the Styler gets Focused and FocusVisible while the ring shows, and InactiveWindow while the window is not active, with focus kept.</summary>
    [Test]
    public async Task An_inactive_window_keeps_focus_and_sets_the_inactive_window_state_until_it_is_activated()
    {
        using var scene = Open(out var row, out var styler);
        var control = row.AddBox(new Rect(0f, 0f, 4f, 4f), Color.White);
        control.AddFocusable(styler);

        scene.PressKey(Key.Tab);
        var focused = styler.State;
        scene.SetActive(false);
        var inactive = styler.State;
        var stillFocused = control.IsFocused;
        scene.SetActive(true);
        var reactivated = styler.State;
        scene.Window.ClearFocus();

        await Assert.That(focused).IsEqualTo(InteractionState.Focused | InteractionState.FocusVisible);
        await Assert.That(inactive).IsEqualTo(InteractionState.Focused | InteractionState.FocusVisible | InteractionState.InactiveWindow);
        await Assert.That(stillFocused).IsTrue();
        await Assert.That(reactivated).IsEqualTo(InteractionState.Focused | InteractionState.FocusVisible);
        await Assert.That(styler.State).IsEqualTo(InteractionState.Idle);
        await Assert.That(scene.Window.IsActive).IsTrue();
    }

    /// <summary>Checks that an Element that gains focus while the window is inactive gets InactiveWindow at once.</summary>
    [Test]
    public async Task An_element_focused_while_the_window_is_inactive_gets_the_inactive_window_state()
    {
        using var scene = Open(out var row, out var styler);
        var control = row.AddBox(new Rect(0f, 0f, 4f, 4f), Color.White);
        control.AddFocusable(styler);

        scene.SetActive(false);
        control.Focus();

        await Assert.That(styler.State).IsEqualTo(InteractionState.Focused | InteractionState.InactiveWindow);
    }

    /// <summary>Checks that deactivating the window cancels the pointer capture, so a press that cannot be released ends.</summary>
    [Test]
    public async Task Deactivating_the_window_cancels_the_pointer_capture()
    {
        using var scene = Open(out var row);
        var holder = new Holder();
        var button = row.AddBox(new Rect(0f, 0f, 20f, 20f), Color.White);
        button.AddBehavior(holder);
        scene.RenderFrames();

        scene.SendPointer(PointerEventKind.Press, new Point(2f, 2f));
        var held = scene.Window.CapturedElement is not null;
        scene.SetActive(false);

        await Assert.That(held).IsTrue();
        await Assert.That(scene.Window.CapturedElement).IsNull();
        await Assert.That(holder.Cancels).IsEqualTo(1);
    }

    /// <summary>Checks that disabling an Element sets Disabled on the Stylers of its Behaviors, and on those of the Elements inside it, and that enabling it clears the state.</summary>
    [Test]
    public async Task Disabling_an_element_sets_the_disabled_state_on_it_and_the_elements_inside()
    {
        using var scene = Open(out var row, out var styler);
        var parent = row.AddBox(new Rect(0f, 0f, 20f, 20f), Color.White);
        var child = parent.AddBox(new Rect(0f, 0f, 10f, 10f), Color.White);
        parent.AddBehavior(new PointerStateBehavior(styler));
        child.AddFocusable(styler);

        parent.IsEnabled = false;
        var disabled = styler.State;
        parent.IsEnabled = true;

        await Assert.That(disabled).IsEqualTo(InteractionState.Disabled);
        await Assert.That(styler.State).IsEqualTo(InteractionState.Idle);
    }

    /// <summary>Checks that moving focus scrolls the Element into view in the scroller above it.</summary>
    [Test]
    public async Task Moving_focus_scrolls_the_element_into_view()
    {
        using var scene = Open(out var row);
        var scroller = row.AddBox(new Rect(0f, 0f, 20f, 20f), Color.White);
        scroller.Overflow = Overflow.Scroll;
        var near = scroller.AddBox(new Rect(0f, 0f, 20f, 10f), Color.White);
        var far = scroller.AddBox(new Rect(0f, 60f, 20f, 10f), Color.White);
        near.IsFocusable = true;
        far.IsFocusable = true;

        near.Focus();
        var atStart = scroller.ScrollOffset;
        scene.PressKey(Key.Tab);
        var afterTab = scroller.ScrollOffset;
        scene.PressKey(Key.Tab);
        var afterWrap = scroller.ScrollOffset;

        await Assert.That(atStart).IsEqualTo(new Point(0f, 0f));
        await Assert.That(afterTab).IsEqualTo(new Point(0f, 50f));
        await Assert.That(afterWrap).IsEqualTo(new Point(0f, 0f));
    }

    /// <summary>Checks that a key that a handler took is not used to move focus, so an Element can own Tab.</summary>
    [Test]
    public async Task A_tab_that_a_handler_took_does_not_move_focus()
    {
        using var scene = Open(out var row);
        var field = Focusable(row, 0f);
        Focusable(row, 10f);
        field.AddBehavior(new Takes());
        field.Focus();

        scene.PressKey(Key.Tab);

        await Assert.That(field.IsFocused).IsTrue();
    }

    /// <summary>Checks that moving focus with Tab, the arrow keys and a window deactivation allocates nothing.</summary>
    [Test]
    [NotInParallel]
    public async Task Moving_focus_with_the_keyboard_allocates_nothing()
    {
        using var scene = Open(out var row);
        var toolbar = row.AddBox(new Rect(0f, 0f, 30f, 4f), Color.White);
        toolbar.FocusScope = FocusScopeKind.Group;
        Focusable(toolbar, 0f);
        Focusable(toolbar, 10f);
        Focusable(row, 40f);
        Focusable(row, 50f);
        for (var i = 0; i < 100; i++)
        {
            scene.PressKey(Key.Tab);
            scene.PressKey(Key.Right);
            scene.SetActive(i % 2 == 0);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++)
        {
            scene.PressKey(Key.Tab);
            scene.PressKey(Key.Down);
            scene.PressKey(Key.Tab, KeyModifiers.Shift);
            scene.SetActive(i % 2 == 0);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(allocated).IsEqualTo(0L);
    }

    /// <summary>Helper: writes the indices of Elements in order, so lists compare in order.</summary>
    /// <param name="ids">The Elements.</param>
    /// <returns>The indices, separated by commas.</returns>
    private static string Join(IEnumerable<ElementId?> ids) => string.Join(",", ids.Select(static id => id?.Index.ToString() ?? "none"));

    /// <summary>Helper: adds a focusable Box of 8 by 4 pixels to a parent.</summary>
    /// <param name="parent">The parent.</param>
    /// <param name="x">The left edge.</param>
    /// <returns>The Box.</returns>
    private static Box Focusable(Box parent, float x)
    {
        var box = parent.AddBox(new Rect(x, 0f, 8f, 4f), Color.White);
        box.IsFocusable = true;

        return box;
    }

    /// <summary>Helper: opens a window with a row Box that fills it.</summary>
    /// <param name="row">The row.</param>
    /// <returns>The scene.</returns>
    private static FakeFontScene Open(out Box row)
    {
        var scene = new FakeFontScene(new RecordingGpuBackend());
        row = scene.Window.AddBox(new Rect(0f, 0f, 64f, 48f), new Color(0f, 0f, 0f, 0f));
        scene.RenderFrames();

        return scene;
    }

    /// <summary>Helper: opens a window with a row Box, and a Styler for a Part.</summary>
    /// <param name="row">The row.</param>
    /// <param name="styler">The Styler.</param>
    /// <returns>The scene.</returns>
    private static FakeFontScene Open(out Box row, out PartStyler styler)
    {
        var scene = new FakeFontScene(new RecordingGpuBackend());
        var part = PartStyle.Create("Test.Part");
        Box box = default;
        PartStyler? made = null;
        scene.Window.Mount(
            (setup, _) =>
            {
                box = setup.AddBox(new Rect(0f, 0f, 64f, 48f), new Color(0f, 0f, 0f, 0f));
                made = setup.Style(box, part);

                return box;
            },
            0);
        scene.RenderFrames();
        (row, styler) = (box, made!);

        return scene;
    }

    /// <summary>A Behavior that takes the pointer on a press and counts the cancel reports.</summary>
    private sealed class Holder : PointerBehavior
    {
        /// <summary>Gets the number of cancel reports.</summary>
        public int Cancels { get; private set; }

        /// <inheritdoc/>
        protected override void OnPointer(in PointerInput pointer, ref InputContext context)
        {
            if (pointer.Kind == PointerEventKind.Press)
                context.CapturePointer();
            else if (pointer.Kind == PointerEventKind.Cancel)
                Cancels++;
        }
    }

    /// <summary>A Behavior that handles the Tab key, as a text field that types tabs does.</summary>
    private sealed class Takes : KeyBehavior
    {
        /// <inheritdoc/>
        protected override void OnKey(in KeyInput key, ref InputContext context)
        {
            if (key.Key == Key.Tab)
                context.Handle();
        }
    }
}
