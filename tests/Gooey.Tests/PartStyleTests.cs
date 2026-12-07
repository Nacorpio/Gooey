using Gooey;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that a Component styles each Part per interaction state from Tokens, through flat tables, and that a state change redraws one Element.</summary>
public sealed class PartStyleTests
{
    /// <summary>The fill of an idle Part.</summary>
    private static readonly Color _idle = new(0.9f, 0.9f, 0.9f);

    /// <summary>The fill of a hovered Part.</summary>
    private static readonly Color _hover = new(0.8f, 0.8f, 0.9f);

    /// <summary>The fill of a pressed Part.</summary>
    private static readonly Color _pressed = new(0.6f, 0.6f, 0.8f);

    /// <summary>The fill of a disabled Part.</summary>
    private static readonly Color _disabled = new(0.5f, 0.5f, 0.5f);

    /// <summary>The fill of a focused Part.</summary>
    private static readonly Color _focused = new(0.7f, 0.9f, 1f);

    /// <summary>Checks that a Part has its idle Style until a state is set, and the Style of a state while it is set.</summary>
    [Test]
    public async Task A_part_has_the_style_of_its_state_while_the_state_is_set()
    {
        var tokens = new Tokens();
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu);
        PartStyler? styler = null;

        scene.Window.Mount(
            (setup, _) =>
            {
                var box = setup.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);
                styler = setup.Style(box, tokens.Button);

                return box;
            },
            0);
        scene.RenderFrames();
        var idle = Fills(gpu);
        styler!.State = InteractionState.Hover;
        scene.RenderFrames();
        var hover = Fills(gpu);
        styler.State = InteractionState.Idle;
        scene.RenderFrames();

        await Assert.That(idle).IsEqualTo(Name(_idle));
        await Assert.That(hover).IsEqualTo(Name(_hover));
        await Assert.That(Fills(gpu)).IsEqualTo(Name(_idle));
    }

    /// <summary>Checks the documented rule for combined states: disabled over pressed over hover over focused, for each property alone.</summary>
    [Test]
    [Arguments(InteractionState.Hover | InteractionState.Pressed, "pressed")]
    [Arguments(InteractionState.Hover | InteractionState.Focused, "hover")]
    [Arguments(InteractionState.Focused | InteractionState.InactiveWindow, "focused")]
    [Arguments(InteractionState.Pressed | InteractionState.Disabled, "disabled")]
    [Arguments(InteractionState.Hover | InteractionState.Pressed | InteractionState.Focused | InteractionState.Disabled, "disabled")]
    [Arguments(InteractionState.InactiveWindow, "idle")]
    public async Task Combined_states_take_each_property_from_the_state_that_wins(InteractionState state, string expected)
    {
        var tokens = new Tokens();
        var table = tokens.Button.Resolve(tokens.Theme, ThemeVariant.Light);

        var fill = table[state].Fill;

        await Assert.That(fill).IsEqualTo(Named(expected));
    }

    /// <summary>Checks that a state that sets one property leaves the others of the lower states in place.</summary>
    [Test]
    public async Task A_state_sets_only_the_properties_it_names()
    {
        var tokens = new Tokens();
        var table = tokens.Button.Resolve(tokens.Theme, ThemeVariant.Light);

        var pressed = table[InteractionState.Pressed];
        var hover = table[InteractionState.Hover];

        await Assert.That(pressed.CornerRadius).IsEqualTo(4f);
        await Assert.That(hover.CornerRadius).IsEqualTo(4f);
        await Assert.That(table[InteractionState.Disabled].TextColor).IsEqualTo(_disabled);
        await Assert.That(pressed.TextColor).IsEqualTo(Color.Black);
        await Assert.That(table[InteractionState.Idle].Font).IsNull();
    }

    /// <summary>Checks that a Text takes the text properties of its Part.</summary>
    [Test]
    public async Task A_text_takes_the_text_properties_of_its_part()
    {
        var tokens = new Tokens();
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        PartStyler? styler = null;
        Text? label = null;

        scene.Window.Mount(
            (setup, _) =>
            {
                var box = setup.AddBox(new Rect(0f, 0f, 40f, 20f), Color.White);
                label = box.AddText(new Point(1f, 1f), "OK", new Font("Fake", 10f), Color.White);
                styler = setup.Style(label.Value, tokens.Button);

                return box;
            },
            0);
        var idle = label!.Value.Color;
        styler!.State = InteractionState.Disabled;

        await Assert.That(idle).IsEqualTo(Color.Black);
        await Assert.That(label.Value.Color).IsEqualTo(_disabled);
    }

    /// <summary>Checks that a Theme change rebuilds the table, and restyles the Parts in their current state.</summary>
    [Test]
    public async Task Replacing_the_theme_restyles_the_parts_in_their_current_state()
    {
        var tokens = new Tokens();
        var app = new Signal<Theme>(tokens.Theme);
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, EnvironmentValues.Empty.WithTheme(app));
        PartStyler? styler = null;
        var green = new Color(0f, 1f, 0f);

        scene.Window.Mount(
            (setup, _) =>
            {
                var box = setup.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);
                styler = setup.Style(box, tokens.Button);

                return box;
            },
            0);
        styler!.State = InteractionState.Hover;
        app.Value = tokens.Theme.Derive().With(tokens.SurfaceHover, green);
        scene.RenderFrames();

        await Assert.That(Fills(gpu)).IsEqualTo(Name(green));
    }

    /// <summary>Checks that switching the Variant restyles the Parts, and that Parts that share a Part Style share one table.</summary>
    [Test]
    public async Task Switching_the_variant_restyles_the_parts_and_builds_one_table_for_all_of_them()
    {
        var tokens = new Tokens();
        var variant = new Signal<ThemeVariant>(ThemeVariant.Light);
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, EnvironmentValues.Empty.WithTheme(tokens.Theme).WithThemeVariant(variant));
        var stylers = new List<PartStyler>();

        scene.Window.Mount(
            (setup, _) =>
            {
                var root = setup.AddBox(new Rect(0f, 0f, 64f, 48f), Color.Black);
                for (var i = 0; i < 3; i++)
                    stylers.Add(setup.Style(root.AddBox(new Rect(i * 10f, 0f, 8f, 8f), Color.Black), tokens.Button));

                return root;
            },
            0);
        var before = tokens.Button.TablesBuilt;
        variant.Value = ThemeVariant.Dark;
        scene.RenderFrames();

        await Assert.That(Fills(gpu)).IsEqualTo(Name(Color.Black, tokens.Dark, tokens.Dark, tokens.Dark));
        await Assert.That(tokens.Button.TablesBuilt - before).IsEqualTo(1);
    }

    /// <summary>Checks that a state change damages only the Element whose state changed.</summary>
    [Test]
    public async Task A_state_change_damages_only_the_element_it_changed()
    {
        var tokens = new Tokens();
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu);
        var stylers = new List<PartStyler>();

        scene.Window.Mount(
            (setup, _) =>
            {
                var root = setup.AddBox(new Rect(0f, 0f, 64f, 48f), Color.Black);
                stylers.Add(setup.Style(root.AddBox(new Rect(2f, 2f, 8f, 8f), Color.Black), tokens.Button));
                stylers.Add(setup.Style(root.AddBox(new Rect(30f, 20f, 8f, 8f), Color.Black), tokens.Button));

                return root;
            },
            0);
        scene.RenderFrames();
        stylers[1].State = InteractionState.Pressed;
        scene.RenderFrames();

        await Assert.That(string.Join("; ", gpu.LastFrame.Damage.ToArray())).IsEqualTo(new PixelRect(29, 19, 10, 10).ToString());
    }

    /// <summary>Checks that changing the state of a thousand Parts allocates nothing on the UI thread, in the calls and in the frame that follows them.</summary>
    [Test]
    public async Task Changing_the_state_of_a_thousand_parts_allocates_nothing()
    {
        var tokens = new Tokens();
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu);
        var stylers = new List<PartStyler>();

        scene.Window.Mount(
            (setup, _) =>
            {
                var root = setup.AddBox(new Rect(0f, 0f, 64f, 48f), Color.Black);
                for (var i = 0; i < 1_000; i++)
                    stylers.Add(setup.Style(root.AddBox(new Rect(i % 60, i / 60 * 2f, 1f, 1f), Color.Black), tokens.Button));

                return root;
            },
            0);
        scene.RenderFrames();
        Toggle(stylers, InteractionState.Hover, InteractionState.Pressed);
        scene.RenderFrames();
        Toggle(stylers, InteractionState.Idle, InteractionState.Hover);
        scene.RenderFrames();

        var before = GC.GetAllocatedBytesForCurrentThread();
        Toggle(stylers, InteractionState.Pressed, InteractionState.Disabled);
        scene.RenderFrames();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(allocated).IsEqualTo(0L);
        await Assert.That(stylers[999].State).IsEqualTo(InteractionState.Disabled);
    }

    /// <summary>Checks that one Part's state does not reach another Part, even of the same Part Style.</summary>
    [Test]
    public async Task One_parts_state_does_not_reach_another_part()
    {
        var tokens = new Tokens();
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu);
        var stylers = new List<PartStyler>();

        scene.Window.Mount(
            (setup, _) =>
            {
                var root = setup.AddBox(new Rect(0f, 0f, 64f, 48f), Color.Black);
                stylers.Add(setup.Style(root.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black), tokens.Button));
                stylers.Add(setup.Style(root.AddBox(new Rect(10f, 0f, 8f, 8f), Color.Black), tokens.Button));

                return root;
            },
            0);
        stylers[0].State = InteractionState.Pressed;
        scene.RenderFrames();

        await Assert.That(Fills(gpu)).IsEqualTo(Name(Color.Black, _pressed, _idle));
    }

    /// <summary>Helper: sets a state on every Styler, over and over, in two rounds.</summary>
    /// <param name="stylers">The Stylers.</param>
    /// <param name="first">The state of the first round.</param>
    /// <param name="second">The state of the second round.</param>
    private static void Toggle(List<PartStyler> stylers, InteractionState first, InteractionState second)
    {
        for (var i = 0; i < stylers.Count; i++)
            stylers[i].State = first;

        for (var i = 0; i < stylers.Count; i++)
            stylers[i].State = second;
    }

    /// <summary>Helper: gets the color a case names.</summary>
    /// <param name="name">The name of the color.</param>
    /// <returns>The color.</returns>
    private static Color Named(string name) => name switch
    {
        "pressed" => _pressed,
        "hover" => _hover,
        "focused" => _focused,
        "disabled" => _disabled,
        _ => _idle,
    };

    /// <summary>Helper: names the colors of the last draw list in the order they are drawn.</summary>
    /// <param name="gpu">The backend that recorded the frame.</param>
    /// <returns>The names, separated by spaces.</returns>
    private static string Fills(RecordingGpuBackend gpu) => Name(gpu.LastFrame.Quads.ToArray().Select(static quad => quad.Color).ToArray());

    /// <summary>Helper: names colors.</summary>
    /// <param name="colors">The colors.</param>
    /// <returns>The names, separated by spaces.</returns>
    private static string Name(params Color[] colors) => string.Join(' ', colors.Select(static color => $"({color.R},{color.G},{color.B})"));

    /// <summary>Helper: the Tokens, the Theme and the Part Style of a Button-like Part.</summary>
    private sealed class Tokens
    {
        /// <summary>Creates the Tokens, the Theme and the Part Style.</summary>
        public Tokens()
        {
            var registry = new TokenRegistry();
            Surface = registry.Declare("color.surface", _idle, "The surface.");
            SurfaceHover = registry.Declare("color.surface-hover", _hover, "The hovered surface.");
            var surfacePressed = registry.Declare("color.surface-pressed", _pressed, "The pressed surface.");
            var surfaceFocused = registry.Declare("color.surface-focused", _focused, "The focused surface.");
            var textColor = registry.Declare("color.text", Color.Black, "The text.");
            var textDisabled = registry.Declare("color.text-disabled", _disabled, "The disabled text.");
            var surfaceDisabled = registry.Declare("color.surface-disabled", _disabled, "The disabled surface.");
            var radius = registry.Declare("radius.md", 4f, "The radius.");
            Dark = new Color(0.2f, 0.2f, 0.2f);
            Theme = Theme.Create(registry).With(ThemeVariant.Dark, Surface, Dark);
            Button = PartStyle.Create("Button.Root")
                .WithFill(Surface)
                .WithFill(InteractionState.Hover, SurfaceHover)
                .WithFill(InteractionState.Pressed, surfacePressed)
                .WithFill(InteractionState.Focused, surfaceFocused)
                .WithFill(InteractionState.Disabled, surfaceDisabled)
                .WithCornerRadius(radius)
                .WithTextColor(textColor)
                .WithTextColor(InteractionState.Disabled, textDisabled);
        }

        /// <summary>Gets the surface Token.</summary>
        public Token<Color> Surface { get; }

        /// <summary>Gets the hovered surface Token.</summary>
        public Token<Color> SurfaceHover { get; }

        /// <summary>Gets the fill that the dark Variant gives the surface.</summary>
        public Color Dark { get; }

        /// <summary>Gets the Theme, whose dark Variant sets the surface.</summary>
        public Theme Theme { get; }

        /// <summary>Gets the Part Style.</summary>
        public PartStyle Button { get; }
    }
}
