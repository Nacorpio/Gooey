using Gooey;
using Gooey.Components;
using Gooey.Input;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests the public Behavior Toggleable on a bare Box, through the headless window, so a Component of an app can use it as the Checkbox does.</summary>
public sealed class ToggleableTests
{
    /// <summary>A point inside the Box of the tests.</summary>
    private static readonly Point _inside = new(20f, 20f);

    /// <summary>The fill of the Part while off.</summary>
    private static readonly Color _off = GooeyTheme.Theme.Get(GooeyTokens.Control, ThemeVariant.Light);

    /// <summary>The fill of the Part while on.</summary>
    private static readonly Color _on = GooeyTheme.Theme.Get(GooeyTokens.Accent, ThemeVariant.Light);

    /// <summary>The fill of the Part while mixed.</summary>
    private static readonly Color _mixed = GooeyTheme.Theme.Get(GooeyTokens.Warning, ThemeVariant.Light);

    /// <summary>Checks that a click, Space and the method all switch the Signal and raise the same event with the new value.</summary>
    [Test]
    public async Task A_click_space_and_toggle_all_switch_the_signal_and_raise_the_same_event()
    {
        using var scene = Open(out var box, out var toggleable, out var isChecked, out _);
        var seen = new List<bool>();
        toggleable.Toggled += seen.Add;
        box.Focus();

        scene.SendPointer(PointerEventKind.Press, _inside);
        scene.SendPointer(PointerEventKind.Release, _inside);
        var afterClick = isChecked.Value;
        scene.SendKey(Key.Space);
        scene.SendKey(Key.Space, KeyEventKind.Up);
        var afterSpace = isChecked.Value;
        var toggled = toggleable.Toggle();

        await Assert.That((afterClick, afterSpace, isChecked.Value)).IsEqualTo((true, false, true));
        await Assert.That(string.Join(",", seen)).IsEqualTo("True,False,True");
        await Assert.That(toggled).IsTrue();
    }

    /// <summary>Checks that Enter toggles by default and does not when the Behavior is set so, as a Checkbox is.</summary>
    [Test]
    public async Task Enter_toggles_unless_the_pressable_is_set_to_ignore_it()
    {
        using var scene = Open(out var box, out var toggleable, out var isChecked, out _);
        box.Focus();

        scene.PressKey(Key.Enter);
        var withEnter = isChecked.Value;
        toggleable.Pressable.InvokesOnEnter = false;
        scene.PressKey(Key.Enter);

        await Assert.That(withEnter).IsTrue();
        await Assert.That(isChecked.Value).IsTrue();
    }

    /// <summary>Checks that a disabled Element does not toggle by the pointer, the keyboard or the method.</summary>
    [Test]
    public async Task A_disabled_element_does_not_toggle()
    {
        using var scene = Open(out var box, out var toggleable, out var isChecked, out _);
        box.IsEnabled = false;

        scene.SendPointer(PointerEventKind.Press, _inside);
        scene.SendPointer(PointerEventKind.Release, _inside);
        scene.PressKey(Key.Enter);
        var toggled = toggleable.Toggle();

        await Assert.That(isChecked.Value).IsFalse();
        await Assert.That(toggled).IsFalse();
    }

    /// <summary>Checks that the Part is drawn in the Variant of the value, also when the Signal is written from elsewhere, which raises no event.</summary>
    [Test]
    public async Task The_part_shows_the_value_also_when_the_signal_is_written_from_elsewhere()
    {
        var gpu = new RecordingGpuBackend();
        using var scene = Open(out _, out var toggleable, out var isChecked, out _, gpu);
        var raised = 0;
        toggleable.Toggled += _ => raised++;

        var off = gpu.LastFrame.Quads.ToArray()[0].Color;
        isChecked.Value = true;
        scene.RenderFrames();
        var on = gpu.LastFrame.Quads.ToArray()[0].Color;
        isChecked.Value = false;
        scene.RenderFrames();

        await Assert.That(off).IsEqualTo(_off);
        await Assert.That(on).IsEqualTo(_on);
        await Assert.That(gpu.LastFrame.Quads.ToArray()[0].Color).IsEqualTo(_off);
        await Assert.That(raised).IsEqualTo(0);
    }

    /// <summary>Checks that a mixed value shows the Mixed Variant over the value, and that toggling it clears it and checks it.</summary>
    [Test]
    public async Task Toggling_a_mixed_element_clears_the_mix_and_checks_it()
    {
        var gpu = new RecordingGpuBackend();
        var isMixed = new Signal<bool>(true);
        using var scene = Open(out var box, out var toggleable, out var isChecked, out _, gpu, isMixed);
        box.Focus();
        var shownMixed = gpu.LastFrame.Quads.ToArray()[0].Color;
        var declaredMixed = toggleable.Automation.States;

        scene.SendKey(Key.Space);
        scene.SendKey(Key.Space, KeyEventKind.Up);
        scene.RenderFrames();

        await Assert.That(shownMixed).IsEqualTo(_mixed);
        await Assert.That(declaredMixed & (AutomationStates.Mixed | AutomationStates.Checked)).IsEqualTo(AutomationStates.Mixed);
        await Assert.That((isMixed.Value, isChecked.Value)).IsEqualTo((false, true));
        await Assert.That(gpu.LastFrame.Quads.ToArray()[0].Color).IsEqualTo(_on);
    }

    /// <summary>Checks that the Behavior declares its role, name and whether it is on, as data.</summary>
    [Test]
    public async Task The_behavior_declares_its_role_name_and_state_as_data()
    {
        using var scene = Open(out var box, out var toggleable, out var isChecked, out _);
        toggleable.Pressable.Role = AutomationRole.Switch;
        toggleable.Pressable.Name = "Wi-Fi";

        var off = toggleable.Automation;
        isChecked.Value = true;
        var on = toggleable.Automation;
        box.IsEnabled = false;

        await Assert.That(off).IsEqualTo(new AutomationDeclaration(AutomationRole.Switch, "Wi-Fi", AutomationStates.None));
        await Assert.That(on).IsEqualTo(new AutomationDeclaration(AutomationRole.Switch, "Wi-Fi", AutomationStates.Checked));
        await Assert.That(toggleable.Automation.States).IsEqualTo(AutomationStates.Checked | AutomationStates.Disabled);
    }

    /// <summary>Checks that toggling and drawing the frame it changes allocate 0 bytes once the Variants are in use.</summary>
    [Test]
    public async Task Toggling_allocates_nothing_once_the_variants_were_used()
    {
        using var scene = Open(out _, out var toggleable, out _, out _);
        AllocationWarmUp.Run(_ =>
        {
            toggleable.Toggle();
            scene.RenderFrames();
        });

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 200; i++)
        {
            toggleable.Toggle();
            scene.RenderFrames();
        }

        await Assert.That(GC.GetAllocatedBytesForCurrentThread() - before).IsEqualTo(0L);
    }

    /// <summary>Helper: opens a window with a Box of 40 by 30 pixels that toggles a Signal and has a Styler with a look for each value.</summary>
    /// <param name="box">The Box.</param>
    /// <param name="toggleable">The Behavior.</param>
    /// <param name="isChecked">The value.</param>
    /// <param name="styler">The Styler of the Box.</param>
    /// <param name="gpu">The recording backend, or <see langword="null"/> for a new one.</param>
    /// <param name="isMixed">The mixed flag, or <see langword="null"/> for none.</param>
    /// <returns>The scene.</returns>
    private static FakeFontScene Open(out Box box, out Toggleable toggleable, out Signal<bool> isChecked, out PartStyler styler, RecordingGpuBackend? gpu = null, Signal<bool>? isMixed = null)
    {
        var scene = new FakeFontScene(gpu ?? new RecordingGpuBackend(), EnvironmentValues.Empty.WithTheme(GooeyTheme.Theme));
        var part = PartStyle.Create("Test.Toggleable")
            .WithFill(GooeyTokens.Control)
            .WithVariant(ToggleVariants.Checked, static variant => variant.WithFill(GooeyTokens.Accent))
            .WithVariant(ToggleVariants.Mixed, static variant => variant.WithFill(GooeyTokens.Warning));
        var value = new Signal<bool>(false);
        Box made = default;
        PartStyler? madeStyler = null;
        Toggleable? made2 = null;
        scene.Window.Mount(
            (setup, _) =>
            {
                made = setup.AddBox(new Rect(0f, 0f, 40f, 30f), Color.Black);
                madeStyler = setup.Style(made, part);
                made2 = new Toggleable(made.AddPressable(madeStyler), value, isMixed, madeStyler);
                made.AddBehavior(made2);
                made.AddBehavior(new Focusable(madeStyler));

                return made;
            },
            0);
        scene.RenderFrames();
        (box, toggleable, isChecked, styler) = (made, made2!, value, madeStyler!);

        return scene;
    }
}
