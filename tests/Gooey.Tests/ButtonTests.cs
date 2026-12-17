using Gooey;
using Gooey.Commands;
using Gooey.Components;
using Gooey.Input;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests the Button through the headless window: that every way to invoke it gives the same result, that its states are drawn, that the focus ring follows the keyboard, and that hovering one Button redraws only that Button.</summary>
[NotInParallel]
public sealed class ButtonTests
{
    /// <summary>The font family of the fake fonts.</summary>
    private const string Family = "Fake";

    /// <summary>The Theme of the tests.</summary>
    private static readonly Theme _theme = ButtonGrid.MakeTheme(Family);

    /// <summary>Checks that a click, Enter, Space and the Command itself run the same handler with the same arguments.</summary>
    [Test]
    public async Task Invoking_by_pointer_enter_space_and_the_command_gives_the_same_result()
    {
        var invoked = new List<string>();
        using var scene = Open();
        scene.Window.Environment.Get<CommandRegistry>().Register<SaveButtonPressed>(command => invoked.Add(command.Source));
        var button = Mount(scene, new ButtonProps("Save") { OnInvoke = CommandInvocation.Of<SaveButtonPressed>(new(new Dictionary<string, object?> { ["Source"] = "button" })) }, 10f, 10f);
        var inside = Center(button);

        scene.SendPointer(PointerEventKind.Move, inside);
        scene.SendPointer(PointerEventKind.Press, inside);
        scene.SendPointer(PointerEventKind.Release, inside);
        scene.PressKey(Key.Enter);
        scene.SendKey(Key.Space);
        scene.SendKey(Key.Space, KeyEventKind.Up);
        scene.Window.Environment.Get<CommandRegistry>().Invoke("button.save", new(new Dictionary<string, object?> { ["Source"] = "button" }));

        await Assert.That(string.Join(",", invoked)).IsEqualTo("button,button,button,button");
    }

    /// <summary>Checks that the lambda of a Button that only changes the UI runs after its Command, and alone when it has no Command.</summary>
    [Test]
    public async Task A_lambda_runs_after_the_command_and_alone_without_one()
    {
        var log = new List<string>();
        using var scene = Open();
        scene.Window.Environment.Get<CommandRegistry>().Register<SaveButtonPressed>(command => log.Add("command"));
        var withBoth = Mount(scene, new ButtonProps("Both") { OnInvoke = CommandInvocation.Of<SaveButtonPressed>(new(new Dictionary<string, object?> { ["Source"] = "x" })), OnInvokeAction = () => log.Add("lambda") }, 10f, 10f);
        var alone = Mount(scene, new ButtonProps("Alone") { OnInvokeAction = () => log.Add("alone") }, 10f, 50f);

        scene.SendPointer(PointerEventKind.Press, Center(withBoth));
        scene.SendPointer(PointerEventKind.Release, Center(withBoth));
        scene.SendPointer(PointerEventKind.Press, Center(alone));
        scene.SendPointer(PointerEventKind.Release, Center(alone));

        await Assert.That(string.Join(",", log)).IsEqualTo("command,lambda,alone");
    }

    /// <summary>Checks that hovering, pressing and releasing change the face and the label as the Theme says, and a click shows no focus ring.</summary>
    [Test]
    public async Task Hover_and_press_change_the_face_and_a_click_shows_no_focus_ring()
    {
        var gpu = new RecordingGpuBackend();
        using var scene = Open(gpu);
        var button = Mount(scene, new ButtonProps("Save") { Variant = ButtonVariants.Primary }, 10f, 10f);
        scene.RenderFrames();
        var inside = Center(button);

        var idle = Face(gpu);
        scene.SendPointer(PointerEventKind.Move, inside);
        scene.RenderFrames();
        var hover = Face(gpu);
        scene.SendPointer(PointerEventKind.Press, inside);
        scene.RenderFrames();
        var pressed = Face(gpu);
        var ringAfterClick = gpu.LastFrame.Quads.ToArray()[0].Color;
        scene.SendPointer(PointerEventKind.Release, inside);
        scene.RenderFrames();

        await Assert.That(idle).IsEqualTo(_theme.Get(GooeyTokens.Accent, ThemeVariant.Light));
        await Assert.That(hover).IsEqualTo(_theme.Get(GooeyTokens.AccentHover, ThemeVariant.Light));
        await Assert.That(pressed).IsEqualTo(_theme.Get(GooeyTokens.AccentPressed, ThemeVariant.Light));
        await Assert.That(ringAfterClick).IsEqualTo(_theme.Get(GooeyTokens.Transparent, ThemeVariant.Light));
        await Assert.That(Face(gpu)).IsEqualTo(hover);
    }

    /// <summary>Checks that Tab shows the focus ring around the Button, and that pressing it with the pointer afterwards hides the ring while the Button keeps focus.</summary>
    [Test]
    public async Task The_focus_ring_shows_after_tab_and_hides_after_a_pointer_press()
    {
        var gpu = new RecordingGpuBackend();
        using var scene = Open(gpu);
        var button = Mount(scene, new ButtonProps("Save"), 10f, 10f);
        scene.RenderFrames();

        scene.PressKey(Key.Tab);
        scene.RenderFrames();
        var afterTab = gpu.LastFrame.Quads.ToArray()[0];
        scene.SendPointer(PointerEventKind.Press, Center(button));
        scene.RenderFrames();
        var afterPress = gpu.LastFrame.Quads.ToArray()[0];

        await Assert.That(afterTab.Color).IsEqualTo(_theme.Get(GooeyTokens.FocusRing, ThemeVariant.Light));
        await Assert.That(afterTab.Bounds.Width - gpu.LastFrame.Quads.ToArray()[1].Bounds.Width).IsEqualTo(2f * _theme.Get(GooeyTokens.SizeFocusRingWidth, ThemeVariant.Light));
        await Assert.That(afterPress.Color).IsEqualTo(_theme.Get(GooeyTokens.Transparent, ThemeVariant.Light));
        await Assert.That(button.IsFocused).IsTrue();
    }

    /// <summary>Checks that a disabled Button is not invoked by the pointer or the keyboard, takes no focus and is drawn disabled.</summary>
    [Test]
    public async Task A_disabled_button_does_nothing_and_is_drawn_disabled()
    {
        var gpu = new RecordingGpuBackend();
        var invoked = 0;
        using var scene = Open(gpu);
        var button = Mount(scene, new ButtonProps("Save") { IsDisabled = true, OnInvokeAction = () => invoked++ }, 10f, 10f);
        scene.RenderFrames();

        scene.SendPointer(PointerEventKind.Move, Center(button));
        scene.SendPointer(PointerEventKind.Press, Center(button));
        scene.SendPointer(PointerEventKind.Release, Center(button));
        scene.PressKey(Key.Tab);
        scene.PressKey(Key.Enter);
        scene.RenderFrames();

        await Assert.That(invoked).IsEqualTo(0);
        await Assert.That(button.IsFocused).IsFalse();
        await Assert.That(Face(gpu)).IsEqualTo(_theme.Get(GooeyTokens.ControlDisabled, ThemeVariant.Light));
        await Assert.That(gpu.LastFrame.GlyphRuns.ToArray()[0].Color).IsEqualTo(_theme.Get(GooeyTokens.TextDisabled, ThemeVariant.Light));
    }

    /// <summary>Checks that the Button declares its role, name and state as data, and the Transitions of its Parts.</summary>
    [Test]
    public async Task A_button_declares_its_automation_and_transitions_as_data()
    {
        var props = new ButtonProps("Delete") { Name = "Delete file", IsDisabled = true };

        await Assert.That(props.Automation).IsEqualTo(new AutomationDeclaration(AutomationRole.Button, "Delete file", AutomationStates.Disabled));
        await Assert.That(new ButtonProps("Save").Automation).IsEqualTo(new AutomationDeclaration(AutomationRole.Button, "Save", AutomationStates.None));
        await Assert.That(string.Join(",", ButtonParts.Transitions.Select(static transition => $"{transition.Part}:{transition.Property}:{transition.Duration.Name}")))
            .IsEqualTo("Button.Root:fill:motion.fast,Button.Label:text-color:motion.fast,Button.FocusRing:fill:motion.fast,Button.Glyph:text-color:motion.fast");
    }

    /// <summary>Checks that the icon Slot sits before the label, which is on the left for left-to-right and on the right for right-to-left.</summary>
    /// <param name="direction">The flow direction.</param>
    /// <param name="iconIsLeft">Whether the icon is left of the label.</param>
    [Test]
    [Arguments(FlowDirection.Standard, true)]
    [Arguments(FlowDirection.Mirrored, false)]
    public async Task The_icon_sits_before_the_label_in_the_direction_of_the_flow(FlowDirection direction, bool iconIsLeft)
    {
        var gpu = new RecordingGpuBackend();
        using var scene = Open(gpu);
        var root = scene.Window.Root;
        root.FlowDirection = direction;
        Mount(scene, new ButtonProps("Save") { Icon = static slot => slot.AddBox(new Rect(0f, 0f, 16f, 16f), Color.White) }, 10f, 10f);
        scene.RenderFrames();

        var icon = gpu.LastFrame.Quads.ToArray().Single(static quad => quad.Color == Color.White);
        var label = gpu.LastFrame.GlyphRuns.ToArray()[0];

        await Assert.That(icon.Bounds.X < label.Bounds.X).IsEqualTo(iconIsLeft);
        await Assert.That(icon.Bounds.Width).IsEqualTo(16f);
    }

    /// <summary>Checks that hovering one Button in a dense screen damages only that Button, and not the others or the rest of the window.</summary>
    [Test]
    public async Task Hovering_one_button_in_a_dense_screen_redraws_only_that_button()
    {
        var gpu = new RecordingGpuBackend();
        using var scene = Open(gpu, new PixelSize(1920, 1080));
        var buttons = MountDense(scene);
        scene.RenderFrames();
        var target = buttons[(buttons.Count / 2) + 7];
        var bounds = Bounds(target);

        scene.SendPointer(PointerEventKind.Move, Center(target));
        scene.RenderFrames();
        var damage = gpu.LastFrame.Damage.ToArray();

        await Assert.That(buttons.Count).IsGreaterThan(500);
        await Assert.That(damage.Length).IsGreaterThan(0);
        await Assert.That(damage.All(region => Contains(bounds, region))).IsTrue();
    }

    /// <summary>Checks that moving the pointer over the Buttons of a dense screen, and the frames it requests, allocate 0 bytes once the Buttons are mounted.</summary>
    [Test]
    public async Task Hovering_buttons_in_a_dense_screen_allocates_nothing_per_frame()
    {
        using var scene = Open(new RecordingGpuBackend(), new PixelSize(1920, 1080));
        var buttons = MountDense(scene);
        scene.RenderFrames();
        var first = Center(buttons[100]);
        var second = Center(buttons[101]);
        AllocationWarmUp.Run(i =>
        {
            scene.SendPointer(PointerEventKind.Move, i % 2 == 0 ? first : second);
            scene.RenderFrames();
        });

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 200; i++)
        {
            scene.SendPointer(PointerEventKind.Move, i % 2 == 0 ? first : second);
            scene.RenderFrames();
        }

        await Assert.That(GC.GetAllocatedBytesForCurrentThread() - before).IsEqualTo(0L);
    }

    /// <summary>Checks that the Button Scenario, which Windows judges against its Performance Budget, runs here over the recording backend: each move presents a frame, and the UI thread allocates nothing.</summary>
    [Test]
    public async Task The_button_scenario_presents_a_frame_for_each_move_and_allocates_nothing()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend(), Gooey.Scenarios.ButtonScenario.CreateEnvironment(Family), size: Gooey.Scenarios.ButtonScenario.WindowSize);
        var scenario = new Gooey.Scenarios.ButtonScenario(scene.Window, input => scene.Send(input), scene.RenderFrames);
        AllocationWarmUp.Run(_ => scenario.HoverNext());

        var presented = scene.Window.Timeline.FramesPresented;
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 300; i++)
            scenario.HoverNext();

        await Assert.That(GC.GetAllocatedBytesForCurrentThread() - before).IsEqualTo(0L);
        await Assert.That(scene.Window.Timeline.FramesPresented - presented).IsEqualTo(300L);
    }

    /// <summary>Checks that the dark Theme Variant restyles a mounted Button without mounting it again.</summary>
    [Test]
    public async Task Switching_the_theme_variant_restyles_a_mounted_button()
    {
        var gpu = new RecordingGpuBackend();
        var variant = new Signal<ThemeVariant>(ThemeVariant.Light);
        using var scene = new FakeFontScene(gpu, EnvironmentValues.Empty.WithTheme(_theme).WithThemeVariant(variant), size: new PixelSize(200, 100));
        Mount(scene, new ButtonProps("Save"), 10f, 10f);
        scene.RenderFrames();
        var light = Face(gpu);

        variant.Value = ThemeVariant.Dark;
        scene.RenderFrames();

        await Assert.That(light).IsEqualTo(_theme.Get(GooeyTokens.Control, ThemeVariant.Light));
        await Assert.That(Face(gpu)).IsEqualTo(_theme.Get(GooeyTokens.Control, ThemeVariant.Dark));
    }

    /// <summary>Helper: opens a scene in the Gooey Theme with fake fonts.</summary>
    /// <param name="gpu">The recording backend, or <see langword="null"/> for a new one.</param>
    /// <param name="size">The client size, or <see langword="null"/> for 300 by 100 pixels.</param>
    /// <returns>The scene.</returns>
    private static FakeFontScene Open(RecordingGpuBackend? gpu = null, PixelSize? size = null) =>
        new(gpu ?? new RecordingGpuBackend(), EnvironmentValues.Empty.WithTheme(_theme), size: size ?? new PixelSize(300, 100));

    /// <summary>Helper: mounts a Button at a position.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="props">The props.</param>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <returns>The Button.</returns>
    private static Element Mount(FakeFontScene scene, ButtonProps props, float x, float y)
    {
        var button = scene.Window.Mount(Button.Create, props);
        button.Position = new Point(x, y);
        scene.RenderFrames();

        return button;
    }

    /// <summary>Helper: mounts 18 columns of 30 rows of Buttons, which is 540 of them and fills a window of 1920 by 1080.</summary>
    /// <param name="scene">The scene.</param>
    /// <returns>The Buttons, in row order.</returns>
    private static List<Element> MountDense(FakeFontScene scene)
    {
        var buttons = new List<Element>();
        for (var i = 0; i < 540; i++)
        {
            var button = scene.Window.Mount(Button.Create, new ButtonProps($"Item {i}") { Variant = ButtonVariants.Secondary });
            button.Position = new Point(8f + (i % 18 * 104f), 8f + (i / 18 * 34f));
            buttons.Add(button);
        }

        return buttons;
    }

    /// <summary>Helper: the bounds of a Button after the last frame.</summary>
    /// <param name="button">The Button.</param>
    /// <returns>The bounds in window coordinates.</returns>
    private static Rect Bounds(Element button)
    {
        var size = button.LayoutBounds;

        return new Rect(button.WindowPosition.X, button.WindowPosition.Y, size.Width, size.Height);
    }

    /// <summary>Helper: the middle of a Button.</summary>
    /// <param name="button">The Button.</param>
    /// <returns>The point.</returns>
    private static Point Center(Element button)
    {
        var bounds = Bounds(button);

        return new Point(bounds.X + (bounds.Width / 2f), bounds.Y + (bounds.Height / 2f));
    }

    /// <summary>Helper: whether a damage region lies within a rectangle, allowing the pixel an antialiased edge reaches.</summary>
    /// <param name="bounds">The rectangle.</param>
    /// <param name="region">The region.</param>
    /// <returns><see langword="true"/> when the region is inside.</returns>
    private static bool Contains(Rect bounds, PixelRect region) =>
        region.X >= bounds.X - 1f && region.Y >= bounds.Y - 1f && region.Right <= bounds.X + bounds.Width + 1f && region.Bottom <= bounds.Y + bounds.Height + 1f;

    /// <summary>Helper: the fill of the face of the first Button of the last frame.</summary>
    /// <param name="gpu">The recording backend.</param>
    /// <returns>The color.</returns>
    private static Color Face(RecordingGpuBackend gpu) => gpu.LastFrame.Quads.ToArray()[1].Color;
}

/// <summary>Records that the Save Button of the tests was invoked.</summary>
/// <param name="Source">Where the invocation came from.</param>
[Command("button.save", Risk = CommandRisk.Safe)]
public sealed partial record SaveButtonPressed(string Source);
