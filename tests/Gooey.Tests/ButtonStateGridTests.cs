using Gooey;
using Gooey.Components;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests, through the recording backend and the fake fonts, that every sheet of the Button grid draws each Part of each state in the color its Style Variant and Theme Variant give it, which runs on every operating system.</summary>
public sealed class ButtonStateGridTests
{
    /// <summary>The font family of the fake fonts.</summary>
    private const string Family = "Fake";

    /// <summary>Checks the face, the focus ring and the label of every Button of every sheet against the Tokens the Gooey Theme gives them.</summary>
    [Test]
    public async Task Every_state_of_every_style_variant_is_drawn_in_its_tokens_in_every_sheet()
    {
        var failures = new List<string>();
        foreach (var (themeVariant, density, direction) in ButtonGrid.Sheets())
        {
            var gpu = new RecordingGpuBackend();
            using var scene = new FakeFontScene(gpu, ButtonGrid.MakeEnvironment(Family, themeVariant, density), size: new PixelSize(ButtonGrid.SheetWidth, ButtonGrid.SheetHeight));
            ButtonGrid.Mount(scene.Window, Family, themeVariant, direction);
            scene.RenderFrames();

            var theme = ButtonGrid.MakeTheme(Family);
            var quads = gpu.LastFrame.Quads.ToArray();
            var runs = gpu.LastFrame.GlyphRuns.ToArray();
            var cells = ButtonGrid.Variants.Length * ButtonGrid.States.Length;
            if (quads.Length != 1 + (2 * cells) || runs.Length != cells)
            {
                failures.Add($"{ButtonGrid.GoldenName(themeVariant, density, direction)}: {quads.Length} quads and {runs.Length} runs, not {1 + (2 * cells)} and {cells}.");

                continue;
            }

            for (var row = 0; row < ButtonGrid.Variants.Length; row++)
            {
                for (var column = 0; column < ButtonGrid.States.Length; column++)
                {
                    var cell = (row * ButtonGrid.States.Length) + column;
                    var variant = ButtonGrid.Variants[row];
                    var state = ButtonGrid.States[column];
                    Check(failures, $"{ButtonGrid.GoldenName(themeVariant, density, direction)} {variant.Name} {ButtonGrid.StateNames[column]} ring", quads[1 + (2 * cell)].Color, theme.Get(RingToken(state), themeVariant));
                    Check(failures, $"{ButtonGrid.GoldenName(themeVariant, density, direction)} {variant.Name} {ButtonGrid.StateNames[column]} face", quads[2 + (2 * cell)].Color, theme.Get(FaceToken(variant, state), themeVariant));
                    Check(failures, $"{ButtonGrid.GoldenName(themeVariant, density, direction)} {variant.Name} {ButtonGrid.StateNames[column]} label", runs[cell].Color, theme.Get(LabelToken(variant, state), themeVariant));
                }
            }
        }

        await Assert.That(string.Join(Environment.NewLine, failures)).IsEqualTo(string.Empty);
    }

    /// <summary>Checks that a mirrored sheet lays the Buttons out from the right, and a standard sheet from the left.</summary>
    [Test]
    public async Task A_mirrored_sheet_lays_out_its_buttons_from_the_right()
    {
        var standard = FaceXs(FlowDirection.Standard);
        var mirrored = FaceXs(FlowDirection.Mirrored);

        await Assert.That(standard[0]).IsLessThan(standard[^1]);
        await Assert.That(mirrored[0]).IsGreaterThan(mirrored[^1]);
        await Assert.That(mirrored[0] + 10f).IsGreaterThan(ButtonGrid.SheetWidth - 100f);
    }

    /// <summary>Checks that a Density changes the height of a Button, and that the face never gets below the hit target minimum.</summary>
    /// <param name="density">The name of the Density.</param>
    /// <param name="height">The height the face has.</param>
    [Test]
    [Arguments("compact", 24f)]
    [Arguments("normal", 28f)]
    [Arguments("roomy", 35f)]
    public async Task The_density_sets_the_height_of_the_face_and_never_below_the_hit_target_minimum(string density, float height)
    {
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, ButtonGrid.MakeEnvironment(Family, ThemeVariant.Light, new Density(density)), size: new PixelSize(200, 100));
        scene.Window.Mount(Button.Create, new ButtonProps("Save"));
        scene.RenderFrames();

        var face = gpu.LastFrame.Quads.ToArray()[1];

        await Assert.That(face.Bounds.Height).IsEqualTo(height);
        await Assert.That(face.Bounds.Height).IsGreaterThanOrEqualTo(GooeyTokens.SizeHitTargetMinimum.Default);
    }

    /// <summary>Checks that a Density that arrives after the Button is mounted resizes it, without mounting it again.</summary>
    [Test]
    public async Task A_density_that_changes_after_mounting_resizes_the_button()
    {
        var gpu = new RecordingGpuBackend();
        var density = new Signal<Density>(Density.Normal);
        var environment = EnvironmentValues.Empty.WithTheme(ButtonGrid.MakeTheme(Family)).WithDensity(density);
        using var scene = new FakeFontScene(gpu, environment, size: new PixelSize(200, 100));
        scene.Window.Mount(Button.Create, new ButtonProps("Save"));
        scene.RenderFrames();
        var before = gpu.LastFrame.Quads.ToArray()[1].Bounds.Height;

        density.Value = Density.Roomy;
        scene.RenderFrames();

        await Assert.That(before).IsEqualTo(28f);
        await Assert.That(gpu.LastFrame.Quads.ToArray()[1].Bounds.Height).IsEqualTo(35f);
    }

    /// <summary>Helper: the left edges of the faces of the first row of a sheet.</summary>
    /// <param name="direction">The direction of the sheet.</param>
    /// <returns>The edges, in tree order.</returns>
    private static float[] FaceXs(FlowDirection direction)
    {
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, ButtonGrid.MakeEnvironment(Family, ThemeVariant.Light, Density.Normal), size: new PixelSize(ButtonGrid.SheetWidth, ButtonGrid.SheetHeight));
        ButtonGrid.Mount(scene.Window, Family, ThemeVariant.Light, direction);
        scene.RenderFrames();

        return [.. gpu.LastFrame.Quads.ToArray().Skip(1).Where(static (_, i) => i % 2 == 1).Take(ButtonGrid.States.Length).Select(static quad => quad.Bounds.X)];
    }

    /// <summary>Helper: records a failure when two colors differ.</summary>
    /// <param name="failures">The failures.</param>
    /// <param name="what">What was drawn.</param>
    /// <param name="actual">The color that was drawn.</param>
    /// <param name="expected">The color that is expected.</param>
    private static void Check(List<string> failures, string what, Color actual, Color expected)
    {
        if (actual != expected)
            failures.Add($"{what}: drawn {actual}, expected {expected}.");
    }

    /// <summary>Helper: the Token the focus ring of a state is filled with.</summary>
    /// <param name="state">The state.</param>
    /// <returns>The Token.</returns>
    private static Token<Color> RingToken(InteractionState state) => (state & InteractionState.FocusVisible) != 0 ? GooeyTokens.FocusRing : GooeyTokens.Transparent;

    /// <summary>Helper: the Token the face of a Style Variant in a state is filled with.</summary>
    /// <param name="variant">The Style Variant.</param>
    /// <param name="state">The state.</param>
    /// <returns>The Token.</returns>
    private static Token<Color> FaceToken(StyleVariant variant, InteractionState state)
    {
        if ((state & InteractionState.Disabled) != 0)
            return variant == ButtonVariants.Ghost ? GooeyTokens.Transparent : GooeyTokens.ControlDisabled;

        var pressed = (state & InteractionState.Pressed) != 0;
        var hover = (state & InteractionState.Hover) != 0;
        if (variant == ButtonVariants.Primary)
            return pressed ? GooeyTokens.AccentPressed : hover ? GooeyTokens.AccentHover : GooeyTokens.Accent;

        if (variant == ButtonVariants.Danger)
            return pressed ? GooeyTokens.DangerPressed : hover ? GooeyTokens.DangerHover : GooeyTokens.Danger;

        if (pressed)
            return GooeyTokens.ControlPressed;

        if (hover)
            return GooeyTokens.ControlHover;

        return variant == ButtonVariants.Ghost ? GooeyTokens.Transparent : GooeyTokens.Control;
    }

    /// <summary>Helper: the Token the label of a Style Variant in a state is drawn in.</summary>
    /// <param name="variant">The Style Variant.</param>
    /// <param name="state">The state.</param>
    /// <returns>The Token.</returns>
    private static Token<Color> LabelToken(StyleVariant variant, InteractionState state)
    {
        if ((state & InteractionState.Disabled) != 0)
            return GooeyTokens.TextDisabled;

        if (variant == ButtonVariants.Primary)
            return GooeyTokens.TextOnAccent;

        if (variant == ButtonVariants.Danger)
            return GooeyTokens.TextOnDanger;

        return (state & InteractionState.InactiveWindow) != 0 ? GooeyTokens.TextMuted : GooeyTokens.Text;
    }
}
