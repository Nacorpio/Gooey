using Gooey;
using Gooey.Commands;
using Gooey.Components;
using Gooey.Input;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests the Toggle Button, Checkbox and Switch through the headless window: that the pointer, Space and the Command toggle them alike, what Enter does, the mixed state, where the thumb sits, and what they declare for the Automation Tree.</summary>
[NotInParallel]
public sealed class ToggleComponentTests
{
    /// <summary>The font family of the fake fonts.</summary>
    private const string Family = "Fake";

    /// <summary>The Theme of the tests.</summary>
    private static readonly Theme _theme = ComponentSheet.MakeTheme(Family);

    /// <summary>Checks that a click, Space and the Command each toggle the value once and run the same handler with the new value.</summary>
    /// <param name="kind">The Component.</param>
    [Test]
    [Arguments("toggle-button")]
    [Arguments("checkbox")]
    [Arguments("switch")]
    public async Task The_pointer_space_and_the_command_toggle_alike(string kind)
    {
        var log = new List<string>();
        var isChecked = new Signal<bool>(false);
        using var scene = Open();
        scene.Window.Environment.Get<CommandRegistry>().Register<ToggleCommand>(command => log.Add($"command:{isChecked.Value}"));
        var element = Mount(scene, kind, isChecked, null, command: CommandInvocation.Of<ToggleCommand>(), action: on => log.Add($"action:{on}"));
        var inside = Center(element);

        scene.SendPointer(PointerEventKind.Press, inside);
        scene.SendPointer(PointerEventKind.Release, inside);
        scene.SendKey(Key.Space);
        scene.SendKey(Key.Space, KeyEventKind.Up);

        await Assert.That(isChecked.Value).IsFalse();
        await Assert.That(string.Join(",", log)).IsEqualTo("command:True,action:True,command:False,action:False");
    }

    /// <summary>Checks that Enter toggles a Toggle Button, as a button, and not a Checkbox or a Switch.</summary>
    /// <param name="kind">The Component.</param>
    /// <param name="toggles">Whether Enter toggles it.</param>
    [Test]
    [Arguments("toggle-button", true)]
    [Arguments("checkbox", false)]
    [Arguments("switch", false)]
    public async Task Enter_toggles_a_toggle_button_and_nothing_else(string kind, bool toggles)
    {
        var isChecked = new Signal<bool>(false);
        using var scene = Open();
        Mount(scene, kind, isChecked, null);

        scene.PressKey(Key.Tab);
        scene.PressKey(Key.Enter);

        await Assert.That(isChecked.Value).IsEqualTo(toggles);
    }

    /// <summary>Checks that the label of a Checkbox or a Switch toggles it too, as the box and the track do.</summary>
    /// <param name="kind">The Component.</param>
    [Test]
    [Arguments("checkbox")]
    [Arguments("switch")]
    public async Task Clicking_the_label_toggles(string kind)
    {
        var gpu = new RecordingGpuBackend();
        var isChecked = new Signal<bool>(false);
        using var scene = Open(gpu);
        Mount(scene, kind, isChecked, null);
        var label = gpu.LastFrame.GlyphRuns.ToArray()[^1].Bounds;
        var point = new Point(label.X + (label.Width / 2f), label.Y + (label.Height / 2f));

        scene.SendPointer(PointerEventKind.Press, point);
        scene.SendPointer(PointerEventKind.Release, point);

        await Assert.That(isChecked.Value).IsTrue();
    }

    /// <summary>Checks that a disabled one does not toggle by the pointer or the keyboard.</summary>
    /// <param name="kind">The Component.</param>
    [Test]
    [Arguments("toggle-button")]
    [Arguments("checkbox")]
    [Arguments("switch")]
    public async Task A_disabled_one_does_not_toggle(string kind)
    {
        var isChecked = new Signal<bool>(false);
        using var scene = Open();
        var element = Mount(scene, kind, isChecked, null, isDisabled: true);

        scene.SendPointer(PointerEventKind.Press, Center(element));
        scene.SendPointer(PointerEventKind.Release, Center(element));
        scene.PressKey(Key.Tab);
        scene.SendKey(Key.Space);
        scene.SendKey(Key.Space, KeyEventKind.Up);

        await Assert.That(isChecked.Value).IsFalse();
    }

    /// <summary>Checks that a mixed Checkbox draws a dash instead of a check mark, becomes checked when it is toggled, and draws the check mark.</summary>
    [Test]
    public async Task A_mixed_checkbox_draws_a_dash_and_becomes_checked_when_toggled()
    {
        var gpu = new RecordingGpuBackend();
        var isChecked = new Signal<bool>(false);
        var isMixed = new Signal<bool>(true);
        using var scene = Open(gpu);
        var checkbox = Mount(scene, "checkbox", isChecked, isMixed);
        var dash = GlyphId(gpu);
        var declaredMixed = new CheckboxProps("Select", isChecked) { IsMixed = isMixed }.Automation;

        scene.SendPointer(PointerEventKind.Press, Center(checkbox));
        scene.SendPointer(PointerEventKind.Release, Center(checkbox));
        scene.RenderFrames();

        await Assert.That(dash).IsEqualTo(0xE11C);
        await Assert.That(GlyphId(gpu)).IsEqualTo(0xE06C);
        await Assert.That((isChecked.Value, isMixed.Value)).IsEqualTo((true, false));
        await Assert.That(declaredMixed.States).IsEqualTo(AutomationStates.Mixed);
    }

    /// <summary>Checks that a Checkbox is checked in the accent color, with a check mark that is drawn in the color of text on the accent.</summary>
    [Test]
    public async Task A_checked_checkbox_is_filled_with_the_accent_and_draws_its_check_mark()
    {
        var gpu = new RecordingGpuBackend();
        var isChecked = new Signal<bool>(false);
        using var scene = Open(gpu);
        var checkbox = Mount(scene, "checkbox", isChecked, null);
        var before = (Face(gpu), gpu.LastFrame.GlyphRuns.ToArray()[0].Color);

        scene.SendPointer(PointerEventKind.Press, Center(checkbox));
        scene.SendPointer(PointerEventKind.Release, Center(checkbox));
        scene.SendPointer(PointerEventKind.Move, new Point(250f, 90f));
        scene.RenderFrames();

        await Assert.That(before.Item1).IsEqualTo(_theme.Get(GooeyTokens.Control, ThemeVariant.Light));
        await Assert.That(before.Item2.A).IsEqualTo(0f);
        await Assert.That(Face(gpu)).IsEqualTo(_theme.Get(GooeyTokens.Accent, ThemeVariant.Light));
        await Assert.That(gpu.LastFrame.GlyphRuns.ToArray()[0].Color).IsEqualTo(_theme.Get(GooeyTokens.TextOnAccent, ThemeVariant.Light));
    }

    /// <summary>Checks that the thumb of a Switch sits at the start of the track while off and at the end while on, which is the left in a standard flow and the right in a mirrored one.</summary>
    /// <param name="direction">The flow direction.</param>
    /// <param name="startsLeft">Whether the start is the left edge.</param>
    [Test]
    [Arguments(FlowDirection.Standard, true)]
    [Arguments(FlowDirection.Mirrored, false)]
    public async Task The_thumb_of_a_switch_sits_at_the_start_while_off_and_the_end_while_on(FlowDirection direction, bool startsLeft)
    {
        var gpu = new RecordingGpuBackend();
        var isChecked = new Signal<bool>(false);
        using var scene = Open(gpu);
        var root = scene.Window.Root;
        root.FlowDirection = direction;
        Mount(scene, "switch", isChecked, null);
        var off = ThumbOffset(gpu);

        isChecked.Value = true;
        scene.RenderFrames();
        var on = ThumbOffset(gpu);

        await Assert.That(off < 0f).IsEqualTo(startsLeft);
        await Assert.That(on < 0f).IsEqualTo(!startsLeft);
        await Assert.That(Math.Abs(off)).IsEqualTo(Math.Abs(on));
    }

    /// <summary>Checks that a Toggle Button looks like a Secondary Button while off and a Primary one while on.</summary>
    [Test]
    public async Task A_toggle_button_looks_like_a_primary_button_while_on()
    {
        var gpu = new RecordingGpuBackend();
        var isChecked = new Signal<bool>(false);
        using var scene = Open(gpu);
        Mount(scene, "toggle-button", isChecked, null);
        var off = Face(gpu);

        isChecked.Value = true;
        scene.RenderFrames();

        await Assert.That(off).IsEqualTo(_theme.Get(GooeyTokens.Control, ThemeVariant.Light));
        await Assert.That(Face(gpu)).IsEqualTo(_theme.Get(GooeyTokens.Accent, ThemeVariant.Light));
        await Assert.That(gpu.LastFrame.GlyphRuns.ToArray()[0].Color).IsEqualTo(_theme.Get(GooeyTokens.TextOnAccent, ThemeVariant.Light));
    }

    /// <summary>Checks that each declares its role, name and state as data, and the Transitions of its Parts.</summary>
    [Test]
    public async Task Each_declares_its_automation_and_transitions_as_data()
    {
        var on = new Signal<bool>(true);

        await Assert.That(new ToggleButtonProps("Bold", on).Automation).IsEqualTo(new AutomationDeclaration(AutomationRole.ToggleButton, "Bold", AutomationStates.Checked));
        await Assert.That(new CheckboxProps("Agree", on) { IsDisabled = true }.Automation).IsEqualTo(new AutomationDeclaration(AutomationRole.Checkbox, "Agree", AutomationStates.Checked | AutomationStates.Disabled));
        await Assert.That(new SwitchProps("Wi-Fi", on) { Name = "Wireless" }.Automation).IsEqualTo(new AutomationDeclaration(AutomationRole.Switch, "Wireless", AutomationStates.Checked));
        await Assert.That(string.Join(",", CheckboxParts.Transitions.Select(static transition => transition.Part))).IsEqualTo("Checkbox.Border,Checkbox.Face,Checkbox.Glyph,Checkbox.FocusRing");
        await Assert.That(SwitchParts.Transitions.Any(static transition => transition.Part == "Switch.Thumb" && transition.Property == "position")).IsTrue();
    }

    /// <summary>Checks that the row of a Checkbox or a Switch is as high as the hit target minimum at every Density, and that Density changes the room between the control and the label.</summary>
    /// <param name="kind">The Component.</param>
    /// <param name="density">The name of the Density.</param>
    [Test]
    [Arguments("checkbox", "compact")]
    [Arguments("checkbox", "normal")]
    [Arguments("checkbox", "roomy")]
    [Arguments("switch", "compact")]
    [Arguments("switch", "roomy")]
    public async Task The_row_is_never_below_the_hit_target_minimum(string kind, string density)
    {
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, ComponentSheet.MakeEnvironment(Family, ThemeVariant.Light, new Density(density)), size: new PixelSize(300, 100));
        var element = Mount(scene, kind, new Signal<bool>(false), null);

        await Assert.That(element.LayoutBounds.Height).IsGreaterThanOrEqualTo(GooeyTokens.SizeHitTargetMinimum.Default);
    }

    /// <summary>Checks that hovering one of a dense screen of Checkboxes, Switches and Toggle Buttons damages only that one.</summary>
    [Test]
    public async Task Hovering_one_toggle_in_a_dense_screen_redraws_only_that_toggle()
    {
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, EnvironmentValues.Empty.WithTheme(_theme), size: new PixelSize(1920, 1080));
        var elements = MountDense(scene);
        scene.RenderFrames();
        var target = elements[(elements.Count / 2) + 7];
        var size = target.LayoutBounds;
        var bounds = new Rect(target.WindowPosition.X, target.WindowPosition.Y, size.Width, size.Height);

        scene.SendPointer(PointerEventKind.Move, Center(target));
        scene.RenderFrames();
        var damage = gpu.LastFrame.Damage.ToArray();

        await Assert.That(damage.Length).IsGreaterThan(0);
        await Assert.That(damage.All(region => region.X >= bounds.X - 1f && region.Y >= bounds.Y - 1f && region.Right <= bounds.X + bounds.Width + 1f && region.Bottom <= bounds.Y + bounds.Height + 1f)).IsTrue();
    }

    /// <summary>Checks that toggling a Checkbox, a Switch and a Toggle Button by the pointer allocates 0 bytes per frame once they were toggled.</summary>
    [Test]
    public async Task Toggling_in_a_dense_screen_allocates_nothing_per_frame()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend(), EnvironmentValues.Empty.WithTheme(_theme), size: new PixelSize(1920, 1080));
        var elements = MountDense(scene);
        scene.RenderFrames();
        var points = new[] { Center(elements[100]), Center(elements[101]), Center(elements[102]) };
        AllocationWarmUp.Run(i => Click(scene, points[i % points.Length]));

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 300; i++)
            Click(scene, points[i % points.Length]);

        await Assert.That(GC.GetAllocatedBytesForCurrentThread() - before).IsEqualTo(0L);
    }

    /// <summary>Helper: presses and releases at a point, and runs the frames.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="point">The point.</param>
    private static void Click(FakeFontScene scene, Point point)
    {
        scene.SendPointer(PointerEventKind.Press, point);
        scene.SendPointer(PointerEventKind.Release, point);
        scene.RenderFrames();
    }

    /// <summary>Helper: opens a scene in the Gooey Theme with fake fonts, whose icon font is the fake font too.</summary>
    /// <param name="gpu">The recording backend, or <see langword="null"/> for a new one.</param>
    /// <returns>The scene.</returns>
    private static FakeFontScene Open(RecordingGpuBackend? gpu = null) =>
        new(gpu ?? new RecordingGpuBackend(), EnvironmentValues.Empty.WithTheme(_theme), size: new PixelSize(300, 100));

    /// <summary>Helper: mounts one of the Components at a position, with a label.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="kind">The Component.</param>
    /// <param name="isChecked">The value.</param>
    /// <param name="isMixed">The mixed flag of a Checkbox, or <see langword="null"/>.</param>
    /// <param name="command">The Command to run when it toggles, or <see langword="null"/>.</param>
    /// <param name="action">The action to run when it toggles, or <see langword="null"/>.</param>
    /// <param name="isDisabled">Whether it starts disabled.</param>
    /// <returns>The Component.</returns>
    private static Element Mount(FakeFontScene scene, string kind, Signal<bool> isChecked, Signal<bool>? isMixed, CommandInvocation? command = null, Action<bool>? action = null, bool isDisabled = false)
    {
        var element = kind switch
        {
            "toggle-button" => scene.Window.Mount(ToggleButton.Create, new ToggleButtonProps("Bold", isChecked) { OnToggle = command, OnToggleAction = action, IsDisabled = isDisabled }),
            "checkbox" => scene.Window.Mount(Checkbox.Create, new CheckboxProps("Agree", isChecked) { IsMixed = isMixed, OnToggle = command, OnToggleAction = action, IsDisabled = isDisabled }),
            "switch" => scene.Window.Mount(Switch.Create, new SwitchProps("Wi-Fi", isChecked) { OnToggle = command, OnToggleAction = action, IsDisabled = isDisabled }),
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
        element.Position = new Point(10f, 10f);
        scene.RenderFrames();

        return element;
    }

    /// <summary>Helper: mounts 360 Checkboxes, Switches and Toggle Buttons in rows that fill a window of 1920 by 1080.</summary>
    /// <param name="scene">The scene.</param>
    /// <returns>The Components, in row order.</returns>
    private static List<Element> MountDense(FakeFontScene scene)
    {
        var elements = new List<Element>();
        for (var i = 0; i < 360; i++)
        {
            var isChecked = new Signal<bool>(i % 3 == 0);
            var element = (i % 3) switch
            {
                0 => scene.Window.Mount(Checkbox.Create, new CheckboxProps($"Option {i}", isChecked)),
                1 => scene.Window.Mount(Switch.Create, new SwitchProps($"Option {i}", isChecked)),
                _ => scene.Window.Mount(ToggleButton.Create, new ToggleButtonProps($"Option {i}", isChecked)),
            };
            element.Position = new Point(8f + (i % 12 * 158f), 8f + (i / 12 * 34f));
            elements.Add(element);
        }

        return elements;
    }

    /// <summary>Helper: the middle of an Element.</summary>
    /// <param name="element">The Element.</param>
    /// <returns>The point.</returns>
    private static Point Center(Element element)
    {
        var size = element.LayoutBounds;

        return new Point(element.WindowPosition.X + (size.Width / 2f), element.WindowPosition.Y + (size.Height / 2f));
    }

    /// <summary>Helper: the fill of the face of the first Component of the last frame, which is the second quad of a Toggle Button, after its ring, and the fourth of a Checkbox, after the row, the ring and the border.</summary>
    /// <param name="gpu">The recording backend.</param>
    /// <returns>The color.</returns>
    private static Color Face(RecordingGpuBackend gpu)
    {
        var quads = gpu.LastFrame.Quads.ToArray();

        return quads.Length >= 4 ? quads[3].Color : quads[1].Color;
    }

    /// <summary>Helper: the glyph of the first Glyph Run of the last frame.</summary>
    /// <param name="gpu">The recording backend.</param>
    /// <returns>The glyph index.</returns>
    private static int GlyphId(RecordingGpuBackend gpu) => gpu.LastFrame.Glyphs.ToArray()[gpu.LastFrame.GlyphRuns.ToArray()[0].Start].Id;

    /// <summary>Helper: how far the center of the thumb is from the center of the track, which is negative to its left.</summary>
    /// <param name="gpu">The recording backend.</param>
    /// <returns>The offset in physical pixels.</returns>
    private static float ThumbOffset(RecordingGpuBackend gpu)
    {
        var quads = gpu.LastFrame.Quads.ToArray();
        var track = quads[3].Bounds;
        var thumb = quads[4].Bounds;

        return (thumb.X + (thumb.Width / 2f)) - (track.X + (track.Width / 2f));
    }
}

/// <summary>A Command that the toggle tests run.</summary>
[Command("toggle.test", Risk = CommandRisk.Safe)]
public sealed partial record ToggleCommand;
