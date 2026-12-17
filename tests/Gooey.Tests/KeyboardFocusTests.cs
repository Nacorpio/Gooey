using System.Text;
using Gooey;
using Gooey.Commands;
using Gooey.Components;
using Gooey.Input;
using Gooey.Testing;

/// <summary>Tests that key Input Events reach the focused Element and bubble, that a press focuses a focusable Element, that focus is lost with the Element, and that the Focused state is styled.</summary>
public sealed class KeyboardFocusTests
{
    /// <summary>Checks that pressing a focusable Element focuses it, and that the press of a part inside it focuses the Element.</summary>
    [Test]
    public async Task Pressing_a_focusable_element_focuses_it_and_so_does_pressing_inside_it()
    {
        using var scene = Open(out var parent, out var child);
        parent.IsFocusable = true;

        scene.SendPointer(PointerEventKind.Press, new Point(5f, 5f));
        var onParent = scene.Window.FocusedElement?.Id;
        scene.SendPointer(PointerEventKind.Release, new Point(5f, 5f));
        scene.Window.ClearFocus();
        scene.SendPointer(PointerEventKind.Press, new Point(15f, 15f));

        await Assert.That(onParent).IsEqualTo(parent.Id);
        await Assert.That(scene.Window.FocusedElement?.Id).IsEqualTo(parent.Id);
        await Assert.That(child.IsFocused).IsFalse();
        await Assert.That(parent.IsFocused).IsTrue();
    }

    /// <summary>Checks that the nearest focusable Element wins, and that pressing where nothing can take focus leaves the window with none.</summary>
    [Test]
    public async Task The_nearest_focusable_element_wins_and_a_press_elsewhere_clears_focus()
    {
        using var scene = Open(out var parent, out var child);
        parent.IsFocusable = true;
        child.IsFocusable = true;

        scene.SendPointer(PointerEventKind.Press, new Point(15f, 15f));
        var first = scene.Window.FocusedElement?.Id;
        scene.SendPointer(PointerEventKind.Press, new Point(60f, 45f));

        await Assert.That(first).IsEqualTo(child.Id);
        await Assert.That(scene.Window.FocusedElement).IsNull();
    }

    /// <summary>Checks that a key goes to the focused Element, then bubbles to its ancestors and the root, with Interceptors first.</summary>
    [Test]
    public async Task A_key_goes_to_the_focused_element_and_bubbles_up_after_the_interceptors()
    {
        using var scene = Open(out var parent, out var child);
        var log = new List<string>();
        child.IsFocusable = true;
        child.Focus();
        scene.Window.Root.Intercept<KeyInput>((in KeyInput _, ref InputContext _) => log.Add("root-intercept"));
        child.Intercept<KeyInput>((in KeyInput _, ref InputContext _) => log.Add("child-intercept"));
        scene.Window.Root.AddBehavior(new Keys(log, "root"));
        parent.AddBehavior(new Keys(log, "parent"));
        child.AddBehavior(new Keys(log, "child"));

        scene.SendKey(Key.A);

        await Assert.That(string.Join(",", log)).IsEqualTo("root-intercept,child-intercept,child,parent,root");
    }

    /// <summary>Checks that a Behavior that handles a key stops it bubbling.</summary>
    [Test]
    public async Task A_behavior_that_handles_a_key_stops_it_bubbling()
    {
        using var scene = Open(out var parent, out var child);
        var log = new List<string>();
        child.IsFocusable = true;
        child.Focus();
        parent.AddBehavior(new Keys(log, "parent"));
        child.AddBehavior(new Keys(log, "child") { Handles = true });

        scene.SendKey(Key.Enter);

        await Assert.That(string.Join(",", log)).IsEqualTo("child");
    }

    /// <summary>Checks that with no focus a key goes to the root, where a window-level Behavior sees it.</summary>
    [Test]
    public async Task With_no_focus_a_key_goes_to_the_root()
    {
        using var scene = Open(out var parent, out var child);
        var log = new List<string>();
        scene.Window.Root.AddBehavior(new Keys(log, "root"));
        parent.AddBehavior(new Keys(log, "parent"));
        child.AddBehavior(new Keys(log, "child"));

        scene.SendKey(Key.Tab);

        await Assert.That(string.Join(",", log)).IsEqualTo("root");
    }

    /// <summary>Checks the key, the modifier keys, the repeat flag, the timestamp and the key stroke that a key report holds.</summary>
    [Test]
    public async Task A_key_report_holds_the_key_the_modifiers_the_repeat_flag_and_the_timestamp()
    {
        using var scene = Open(out _, out _);
        var seen = new List<KeyInput>();
        scene.Window.Root.Intercept<KeyInput>((in KeyInput key, ref InputContext _) => seen.Add(key));

        scene.SendKey(Key.S, KeyEventKind.Down, KeyModifiers.Ctrl | KeyModifiers.Shift);
        scene.SendKey(Key.S, KeyEventKind.Down, KeyModifiers.Ctrl, isRepeat: true);
        scene.SendKey(Key.S, KeyEventKind.Up);

        await Assert.That(seen.Count).IsEqualTo(3);
        await Assert.That(seen[0].Kind).IsEqualTo(KeyEventKind.Down);
        await Assert.That(seen[0].Key).IsEqualTo(Key.S);
        await Assert.That(seen[0].Modifiers).IsEqualTo(KeyModifiers.Ctrl | KeyModifiers.Shift);
        await Assert.That(seen[0].IsRepeat).IsFalse();
        await Assert.That(seen[0].Timestamp).IsGreaterThan(0L);
        await Assert.That(seen[1].IsRepeat).IsTrue();
        await Assert.That(seen[2].Kind).IsEqualTo(KeyEventKind.Up);
        await Assert.That(seen[0].Stroke).IsEqualTo(new KeyStroke(KeyModifiers.Ctrl | KeyModifiers.Shift, "S"));
    }

    /// <summary>Checks that typed text arrives one character per Unicode scalar value, a surrogate pair as one.</summary>
    [Test]
    public async Task Typed_text_arrives_as_one_character_per_scalar_value()
    {
        using var scene = Open(out _, out var child);
        var typed = new List<int>();
        child.IsFocusable = true;
        child.Focus();
        child.Intercept<KeyInput>((in KeyInput key, ref InputContext _) =>
        {
            if (key.Kind == KeyEventKind.Character)
                typed.Add(key.Character.Value);
        });

        scene.SendText("aé\U0001F600");

        await Assert.That(typed.Count).IsEqualTo(3);
        await Assert.That(typed[0]).IsEqualTo('a');
        await Assert.That(typed[1]).IsEqualTo(0xE9);
        await Assert.That(typed[2]).IsEqualTo(0x1F600);
        await Assert.That(new Rune(typed[2]).Utf16SequenceLength).IsEqualTo(2);
    }

    /// <summary>Checks that every key of the set has a name that a key stroke reads back, so Key Bindings can name it.</summary>
    [Test]
    public async Task Every_key_has_a_name_that_reads_back_to_the_key()
    {
        var failures = new List<string>();
        foreach (var key in Enum.GetValues<Key>())
        {
            if (key == Key.None)
                continue;

            if (!KeyNames.TryParse(KeyNames.GetName(key), out var parsed) || parsed != key)
                failures.Add(key.ToString());
        }

        KeyNames.TryParse("pageup", out var pageUp);
        KeyNames.TryParse("1", out var one);
        var found = KeyNames.TryParse("NoSuchKey", out var none);

        await Assert.That(string.Join(",", failures)).IsEqualTo("");
        await Assert.That(pageUp).IsEqualTo(Key.PageUp);
        await Assert.That(one).IsEqualTo(Key.D1);
        await Assert.That(found).IsFalse();
        await Assert.That(none).IsEqualTo(Key.None);
    }

    /// <summary>Checks that the key stroke of a key report equals the stroke a Key Binding writes for the same press.</summary>
    [Test]
    [Arguments(Key.S, KeyModifiers.Ctrl, "Ctrl+S")]
    [Arguments(Key.Enter, KeyModifiers.None, "Enter")]
    [Arguments(Key.D1, KeyModifiers.Alt | KeyModifiers.Shift, "Alt+Shift+1")]
    [Arguments(Key.F5, KeyModifiers.None, "f5")]
    [Arguments(Key.PageDown, KeyModifiers.Ctrl, "Ctrl+PageDown")]
    public async Task The_key_stroke_of_a_report_equals_the_one_a_key_binding_writes(Key key, KeyModifiers modifiers, string written)
    {
        var parsed = KeyStroke.TryParse(written, out var stroke);
        var report = new KeyInput(KeyEventKind.Down, key, default, modifiers);

        await Assert.That(parsed).IsTrue();
        await Assert.That(report.Stroke).IsEqualTo(stroke);
    }

    /// <summary>Checks that removing the focused Element, or one above it, leaves the window with no focus and reports it.</summary>
    [Test]
    public async Task Removing_the_focused_element_or_one_above_it_loses_focus()
    {
        using var scene = Open(out var parent, out var child);
        var changes = new List<(bool Previous, bool Current)>();
        scene.Window.FocusChanged += (Window _, in FocusChange change) => changes.Add((change.Previous is { IsRemoved: true }, change.Current is not null));
        child.IsFocusable = true;
        child.Focus();

        parent.Remove();
        scene.RenderFrames();

        await Assert.That(scene.Window.FocusedElement).IsNull();
        await Assert.That(changes.Count).IsEqualTo(2);
        await Assert.That(changes[0]).IsEqualTo((false, true));
        await Assert.That(changes[1]).IsEqualTo((true, false));
    }

    /// <summary>Checks that keys go to the root after the focused Element was removed.</summary>
    [Test]
    public async Task After_the_focused_element_is_removed_keys_go_to_the_root()
    {
        using var scene = Open(out var parent, out var child);
        var log = new List<string>();
        scene.Window.Root.AddBehavior(new Keys(log, "root"));
        child.IsFocusable = true;
        child.Focus();
        child.Remove();

        scene.SendKey(Key.A);

        await Assert.That(string.Join(",", log)).IsEqualTo("root");
        await Assert.That(((Element)parent).IsRemoved).IsFalse();
    }

    /// <summary>Checks that disabling the focused Element, or one above it, takes focus away, and that a disabled Element cannot take it.</summary>
    [Test]
    public async Task Disabling_the_focused_element_or_one_above_it_loses_focus()
    {
        using var scene = Open(out var parent, out var child);
        child.IsFocusable = true;
        child.Focus();

        parent.IsEnabled = false;
        var lostOnAncestor = scene.Window.FocusedElement is null;
        var focusedWhileDisabled = child.Focus();
        scene.SendPointer(PointerEventKind.Press, new Point(15f, 15f));
        var focusedByPress = scene.Window.FocusedElement is not null;
        parent.IsEnabled = true;
        child.Focus();
        child.IsEnabled = false;

        await Assert.That(lostOnAncestor).IsTrue();
        await Assert.That(focusedWhileDisabled).IsFalse();
        await Assert.That(focusedByPress).IsFalse();
        await Assert.That(scene.Window.FocusedElement).IsNull();
    }

    /// <summary>Checks Focus, Blur, and that an Element that is not focusable refuses focus, or loses it when it stops being focusable.</summary>
    [Test]
    public async Task Focus_and_blur_move_focus_only_for_focusable_elements()
    {
        using var scene = Open(out var parent, out var child);
        var refused = child.Focus();
        child.IsFocusable = true;
        parent.IsFocusable = true;
        var granted = child.Focus();
        var moved = parent.Focus();
        var childFocusedAfterMove = child.IsFocused;
        parent.Blur();
        var afterBlur = scene.Window.FocusedElement;
        parent.Focus();
        parent.IsFocusable = false;

        await Assert.That(refused).IsFalse();
        await Assert.That(granted).IsTrue();
        await Assert.That(moved).IsTrue();
        await Assert.That(childFocusedAfterMove).IsFalse();
        await Assert.That(afterBlur).IsNull();
        await Assert.That(scene.Window.FocusedElement).IsNull();
    }

    /// <summary>Checks that the focus changes of a window are reported with the Element that lost focus and the one that gained it.</summary>
    [Test]
    public async Task Focus_changes_name_the_previous_and_the_current_element()
    {
        using var scene = Open(out var parent, out var child);
        var changes = new List<(ElementId? Previous, ElementId? Current)>();
        scene.Window.FocusChanged += (Window _, in FocusChange change) => changes.Add((change.Previous?.Id, change.Current?.Id));
        parent.IsFocusable = true;
        child.IsFocusable = true;

        child.Focus();
        child.Focus();
        parent.Focus();
        scene.Window.ClearFocus();
        scene.Window.ClearFocus();

        await Assert.That(changes.Count).IsEqualTo(3);
        await Assert.That(changes[0]).IsEqualTo(((ElementId?)null, (ElementId?)child.Id));
        await Assert.That(changes[1]).IsEqualTo(((ElementId?)child.Id, (ElementId?)parent.Id));
        await Assert.That(changes[2]).IsEqualTo(((ElementId?)parent.Id, (ElementId?)null));
    }

    /// <summary>Checks that the FocusVisible state is set on the focused Element's Styler once the keyboard is used, and not after a pointer press, so the Part Style of the focus ring, which fills with the focus ring Token, applies and ends with focus.</summary>
    [Test]
    public async Task The_focus_ring_part_style_applies_while_the_element_has_focus()
    {
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, EnvironmentValues.Empty.WithTheme(GooeyTheme.Theme));
        var ringPart = PartStyle.Create("Test.FocusRing")
            .WithFill(GooeyTokens.Background)
            .WithFill(InteractionState.FocusVisible, GooeyTokens.FocusRing);
        var ringWidth = GooeyTheme.Theme.Get(GooeyTokens.SizeFocusRingWidth, ThemeVariant.Light);
        Box control = default;
        Box ring = default;
        scene.Window.Mount(
            (setup, _) =>
            {
                ring = setup.AddBox(new Rect(8f, 8f, 20f + (2f * ringWidth), 20f + (2f * ringWidth)), Color.Black);
                var styler = setup.Style(ring, ringPart);
                control = ring.AddBox(new Rect(ringWidth, ringWidth, 20f, 20f), Color.White);
                control.AddFocusable(styler);

                return ring;
            },
            0);
        scene.RenderFrames();
        var idle = gpu.LastFrame.Quads.ToArray()[0].Color;

        scene.SendPointer(PointerEventKind.Press, new Point(20f, 20f));
        scene.RenderFrames();
        var afterPress = gpu.LastFrame.Quads.ToArray()[0].Color;
        scene.PressKey(Key.A);
        scene.RenderFrames();
        var focused = gpu.LastFrame.Quads.ToArray()[0].Color;
        scene.Window.ClearFocus();
        scene.RenderFrames();

        await Assert.That(control.IsFocused).IsFalse();
        await Assert.That(idle).IsEqualTo(GooeyTheme.Theme.Get(GooeyTokens.Background, ThemeVariant.Light));
        await Assert.That(afterPress).IsEqualTo(idle);
        await Assert.That(focused).IsEqualTo(GooeyTheme.Theme.Get(GooeyTokens.FocusRing, ThemeVariant.Light));
        await Assert.That(gpu.LastFrame.Quads.ToArray()[0].Color).IsEqualTo(idle);
        await Assert.That(ring.Bounds.Width).IsEqualTo(20f + (2f * ringWidth));
    }

    /// <summary>Checks that delivering key down, key up and character reports to the focused Element and up through its ancestors allocates nothing.</summary>
    [Test]
    [NotInParallel]
    public async Task Delivering_a_key_allocates_nothing()
    {
        using var scene = Open(out var parent, out var child);
        var counting = new Keys([], "child");
        child.IsFocusable = true;
        child.Focus();
        scene.Window.Root.Intercept<KeyInput>(static (in KeyInput _, ref InputContext _) => { });
        parent.AddBehavior(new Keys([], "parent") { Quiet = true });
        child.AddBehavior(counting);
        counting.Quiet = true;
        var warmRounds = 0;
        AllocationWarmUp.Run(_ =>
        {
            scene.PressKey(Key.A);
            scene.SendText("a");
            warmRounds++;
        });

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++)
        {
            scene.PressKey(Key.A, KeyModifiers.Ctrl);
            scene.SendKey(Key.A, KeyEventKind.Down, isRepeat: true);
            scene.SendText("a\U0001F600");
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(allocated).IsEqualTo(0L);
        await Assert.That(counting.Count).IsEqualTo((3 * warmRounds) + 5000);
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

    /// <summary>A Behavior that writes its name to a log, counts the reports, and handles them when asked.</summary>
    /// <param name="log">The log.</param>
    /// <param name="name">The name.</param>
    private sealed class Keys(List<string> log, string name) : KeyBehavior
    {
        /// <summary>Gets or sets whether the Behavior handles the report.</summary>
        public bool Handles { get; set; }

        /// <summary>Gets or sets whether the Behavior skips the log, so it allocates nothing.</summary>
        public bool Quiet { get; set; }

        /// <summary>Gets the number of reports.</summary>
        public int Count { get; private set; }

        /// <inheritdoc/>
        protected override void OnKey(in KeyInput key, ref InputContext context)
        {
            Count++;
            if (!Quiet)
                log.Add(name);

            if (Handles)
                context.Handle();
        }
    }
}
