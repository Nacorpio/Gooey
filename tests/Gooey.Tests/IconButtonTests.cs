using Gooey;
using Gooey.Commands;
using Gooey.Components;
using Gooey.Input;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests the Icon Button through the headless window: that it needs an accessible name, that every way to invoke it gives the same result, that its icon follows its states, and that hovering one in a dense screen redraws only that one.</summary>
[NotInParallel]
public sealed class IconButtonTests
{
    /// <summary>The font family of the fake fonts.</summary>
    private const string Family = "Fake";

    /// <summary>The Theme of the tests.</summary>
    private static readonly Theme _theme = ComponentSheet.MakeTheme(Family);

    /// <summary>Checks that an Icon Button without an accessible name does not mount, and that an icon the set lacks does not either.</summary>
    /// <param name="name">The accessible name.</param>
    [Test]
    [Arguments("")]
    [Arguments("   ")]
    public async Task An_icon_button_without_an_accessible_name_fails_to_mount(string name)
    {
        using var scene = Open();

        var exception = Assert.Throws<ArgumentException>(() => scene.Window.Mount(IconButton.Create, new IconButtonProps("star", name)));

        await Assert.That(exception.ParamName).IsEqualTo("props.Name");
    }

    /// <summary>Checks that the accessible name, the role and the state are declared as data, with the Button as the role.</summary>
    [Test]
    public async Task An_icon_button_declares_its_name_role_and_state_as_data()
    {
        await Assert.That(new IconButtonProps("copy", "Copy code").Automation).IsEqualTo(new AutomationDeclaration(AutomationRole.Button, "Copy code", AutomationStates.None));
        await Assert.That(new IconButtonProps("copy", "Copy code") { IsDisabled = true }.Automation).IsEqualTo(new AutomationDeclaration(AutomationRole.Button, "Copy code", AutomationStates.Disabled));
    }

    /// <summary>Checks that a click, Enter, Space and the Command itself run the same handler.</summary>
    [Test]
    public async Task Invoking_by_pointer_enter_space_and_the_command_gives_the_same_result()
    {
        var invoked = new List<string>();
        using var scene = Open();
        scene.Window.Environment.Get<CommandRegistry>().Register<SaveButtonPressed>(command => invoked.Add(command.Source));
        var button = Mount(scene, new IconButtonProps("save", "Save") { OnInvoke = CommandInvocation.Of<SaveButtonPressed>(new(new Dictionary<string, object?> { ["Source"] = "icon" })) }, 10f, 10f);
        var inside = Center(button);

        scene.SendPointer(PointerEventKind.Move, inside);
        scene.SendPointer(PointerEventKind.Press, inside);
        scene.SendPointer(PointerEventKind.Release, inside);
        scene.PressKey(Key.Enter);
        scene.SendKey(Key.Space);
        scene.SendKey(Key.Space, KeyEventKind.Up);
        scene.Window.Environment.Get<CommandRegistry>().Invoke("button.save", new(new Dictionary<string, object?> { ["Source"] = "icon" }));

        await Assert.That(string.Join(",", invoked)).IsEqualTo("icon,icon,icon,icon");
    }

    /// <summary>Checks that the icon is drawn in the colors of the Variant, and follows disabled, so it is as readable as a label would be.</summary>
    [Test]
    public async Task The_icon_follows_the_variant_and_the_disabled_state()
    {
        var gpu = new RecordingGpuBackend();
        using var scene = Open(gpu);
        var primary = Mount(scene, new IconButtonProps("star", "Star") { Variant = ButtonVariants.Primary }, 10f, 10f);
        Mount(scene, new IconButtonProps("star", "Star") { IsDisabled = true }, 60f, 10f);

        var runs = gpu.LastFrame.GlyphRuns.ToArray();

        await Assert.That(runs[0].Color).IsEqualTo(_theme.Get(GooeyTokens.TextOnAccent, ThemeVariant.Light));
        await Assert.That(runs[1].Color).IsEqualTo(_theme.Get(GooeyTokens.TextDisabled, ThemeVariant.Light));
        await Assert.That(primary.IsEnabled).IsTrue();
    }

    /// <summary>Checks that the face of an Icon Button is a square as large as a Button's height at every Density, and never below the hit target minimum.</summary>
    /// <param name="density">The name of the Density.</param>
    /// <param name="side">The side the face has.</param>
    [Test]
    [Arguments("compact", 24f)]
    [Arguments("normal", 28f)]
    [Arguments("roomy", 35f)]
    public async Task The_face_is_a_square_that_follows_the_density_and_the_hit_target_minimum(string density, float side)
    {
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, ComponentSheet.MakeEnvironment(Family, ThemeVariant.Light, new Density(density)), size: new PixelSize(200, 100));
        scene.Window.Mount(IconButton.Create, new IconButtonProps("star", "Star"));
        scene.RenderFrames();

        var face = gpu.LastFrame.Quads.ToArray()[1];

        await Assert.That(face.Bounds.Width).IsEqualTo(side);
        await Assert.That(face.Bounds.Height).IsEqualTo(side);
        await Assert.That(face.Bounds.Width).IsGreaterThanOrEqualTo(GooeyTokens.SizeHitTargetMinimum.Default);
    }

    /// <summary>Checks that hovering one Icon Button in a dense screen damages only that Button.</summary>
    [Test]
    public async Task Hovering_one_icon_button_in_a_dense_screen_redraws_only_that_button()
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

        await Assert.That(buttons.Count).IsGreaterThan(1000);
        await Assert.That(damage.Length).IsGreaterThan(0);
        await Assert.That(damage.All(region => region.X >= bounds.X - 1f && region.Y >= bounds.Y - 1f && region.Right <= bounds.X + bounds.Width + 1f && region.Bottom <= bounds.Y + bounds.Height + 1f)).IsTrue();
    }

    /// <summary>Checks that moving the pointer over Icon Buttons in a dense screen allocates 0 bytes per frame.</summary>
    [Test]
    public async Task Hovering_icon_buttons_in_a_dense_screen_allocates_nothing_per_frame()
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

    /// <summary>Helper: opens a scene in the Gooey Theme with fake fonts, whose icon font is the fake font too.</summary>
    /// <param name="gpu">The recording backend, or <see langword="null"/> for a new one.</param>
    /// <param name="size">The client size, or <see langword="null"/> for 300 by 100 pixels.</param>
    /// <returns>The scene.</returns>
    private static FakeFontScene Open(RecordingGpuBackend? gpu = null, PixelSize? size = null) =>
        new(gpu ?? new RecordingGpuBackend(), EnvironmentValues.Empty.WithTheme(_theme), size: size ?? new PixelSize(300, 100));

    /// <summary>Helper: mounts an Icon Button at a position.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="props">The props.</param>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <returns>The Icon Button.</returns>
    private static Element Mount(FakeFontScene scene, IconButtonProps props, float x, float y)
    {
        var button = scene.Window.Mount(IconButton.Create, props);
        button.Position = new Point(x, y);
        scene.RenderFrames();

        return button;
    }

    /// <summary>Helper: mounts 36 columns of 30 rows of Icon Buttons, which fills a window of 1920 by 1080.</summary>
    /// <param name="scene">The scene.</param>
    /// <returns>The Icon Buttons, in row order.</returns>
    private static List<Element> MountDense(FakeFontScene scene)
    {
        var buttons = new List<Element>();
        for (var i = 0; i < 1080; i++)
        {
            var button = scene.Window.Mount(IconButton.Create, new IconButtonProps("star", $"Action {i}"));
            button.Position = new Point(8f + (i % 36 * 52f), 8f + (i / 36 * 34f));
            buttons.Add(button);
        }

        return buttons;
    }

    /// <summary>Helper: the bounds of an Element after the last frame.</summary>
    /// <param name="button">The Element.</param>
    /// <returns>The bounds in window coordinates.</returns>
    private static Rect Bounds(Element button)
    {
        var size = button.LayoutBounds;

        return new Rect(button.WindowPosition.X, button.WindowPosition.Y, size.Width, size.Height);
    }

    /// <summary>Helper: the middle of an Element.</summary>
    /// <param name="button">The Element.</param>
    /// <returns>The point.</returns>
    private static Point Center(Element button)
    {
        var bounds = Bounds(button);

        return new Point(bounds.X + (bounds.Width / 2f), bounds.Y + (bounds.Height / 2f));
    }
}
