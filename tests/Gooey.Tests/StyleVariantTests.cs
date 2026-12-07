using Gooey;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that a Component author declares Style Variants of a Part, that a Theme styles them through Tokens, and that choosing one is part of the table lookup.</summary>
public sealed class StyleVariantTests
{
    /// <summary>The default fill.</summary>
    private static readonly Color _idle = new(0.9f, 0.9f, 0.9f);

    /// <summary>The default hover fill.</summary>
    private static readonly Color _hover = new(0.8f, 0.8f, 0.9f);

    /// <summary>The default pressed fill.</summary>
    private static readonly Color _pressed = new(0.6f, 0.6f, 0.8f);

    /// <summary>The danger fill a Theme sets.</summary>
    private static readonly Color _danger = new(0.8f, 0.1f, 0.1f);

    /// <summary>The danger hover fill a Theme sets.</summary>
    private static readonly Color _dangerHover = new(0.9f, 0.2f, 0.2f);

    /// <summary>The primary fill a Theme sets.</summary>
    private static readonly Color _primary = new(0.1f, 0.3f, 0.9f);

    /// <summary>Checks that Variants are compared by name, that the default one is called default, and that an empty name is refused.</summary>
    [Test]
    public async Task Variants_are_compared_by_name_and_the_default_one_is_called_default()
    {
        await Assert.That(new StyleVariant("danger")).IsEqualTo(Variants.Danger);
        await Assert.That(Variants.Danger).IsNotEqualTo(Variants.Primary);
        await Assert.That(default(StyleVariant)).IsEqualTo(StyleVariant.Default);
        await Assert.That(StyleVariant.Default.Name).IsEqualTo("default");
        await Assert.That(() => new StyleVariant("")).Throws<ArgumentException>();
    }

    /// <summary>Checks that one Part is drawn in two Variants, each as the Theme styles it, and in the default look without one.</summary>
    [Test]
    public async Task One_part_is_drawn_in_two_variants_each_as_the_theme_styles_it()
    {
        var tokens = new Tokens();
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, EnvironmentValues.Empty.WithTheme(tokens.Theme));

        scene.Window.Mount(
            (setup, _) =>
            {
                var root = setup.AddBox(new Rect(0f, 0f, 64f, 48f), Color.Black);
                setup.Style(root.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black), tokens.Button);
                setup.Style(root.AddBox(new Rect(10f, 0f, 8f, 8f), Color.Black), tokens.Button, Variants.Danger);
                setup.Style(root.AddBox(new Rect(20f, 0f, 8f, 8f), Color.Black), tokens.Button, Variants.Primary);

                return root;
            },
            0);
        scene.RenderFrames();

        await Assert.That(Fills(gpu)).IsEqualTo(Name(Color.Black, _idle, _danger, _primary));
    }

    /// <summary>Checks that a Theme that does not style a Variant gives the default look, and so does a window without a Theme.</summary>
    [Test]
    public async Task A_theme_that_does_not_style_a_variant_gives_the_default_look()
    {
        var tokens = new Tokens();
        var bare = Theme.Create(tokens.Registry);

        var styled = tokens.Button.Resolve(bare, ThemeVariant.Light, Variants.Danger);
        var withoutTheme = tokens.Button.Resolve(null, ThemeVariant.Light, Variants.Danger);

        await Assert.That(styled[InteractionState.Idle].Fill).IsEqualTo(_idle);
        await Assert.That(withoutTheme[InteractionState.Idle].Fill).IsEqualTo(_idle);
    }

    /// <summary>Checks that a Variant replaces the properties and states it sets, and that every other state keeps the default look.</summary>
    [Test]
    public async Task A_variant_replaces_what_it_sets_and_every_other_state_keeps_the_default_look()
    {
        var tokens = new Tokens();

        var table = tokens.Button.Resolve(tokens.Theme, ThemeVariant.Light, Variants.Danger);

        await Assert.That(table[InteractionState.Idle].Fill).IsEqualTo(_danger);
        await Assert.That(table[InteractionState.Hover].Fill).IsEqualTo(_dangerHover);
        await Assert.That(table[InteractionState.Pressed].Fill).IsEqualTo(_pressed);
        await Assert.That(table[InteractionState.Idle].CornerRadius).IsEqualTo(4f);
    }

    /// <summary>Checks that the Variant of a Part can change, which restyles that Part and only it.</summary>
    [Test]
    public async Task Changing_the_variant_restyles_that_part_only()
    {
        var tokens = new Tokens();
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, EnvironmentValues.Empty.WithTheme(tokens.Theme));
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
        stylers[1].Variant = Variants.Danger;
        stylers[1].State = InteractionState.Hover;
        scene.RenderFrames();

        await Assert.That(Fills(gpu)).IsEqualTo(Name(Color.Black, _idle, _dangerHover));
        await Assert.That(stylers[1].Variant).IsEqualTo(Variants.Danger);
    }

    /// <summary>Checks that an unknown Variant is reported with the Part and Variant names, once, and that the default look is used.</summary>
    [Test]
    public async Task An_unknown_variant_is_reported_with_both_names_and_the_default_look_is_used()
    {
        var tokens = new Tokens();
        var reports = new List<string>();
        void OnReported(string message) => reports.Add(message);
        StyleDiagnostics.Reported += OnReported;
        try
        {
            var first = tokens.Button.Resolve(tokens.Theme, ThemeVariant.Light, new StyleVariant("sparkly"));
            var second = tokens.Button.Resolve(tokens.Theme, ThemeVariant.Dark, new StyleVariant("sparkly"));

            await Assert.That(first[InteractionState.Idle].Fill).IsEqualTo(_idle);
            await Assert.That(second[InteractionState.Idle].Fill).IsEqualTo(_idle);
            await Assert.That(reports.Count).IsEqualTo(1);
            await Assert.That(reports[0]).Contains("Button.Root");
            await Assert.That(reports[0]).Contains("sparkly");
        }
        finally
        {
            StyleDiagnostics.Reported -= OnReported;
        }
    }

    /// <summary>Checks that Parts of one Variant share one table, and that each Variant builds one.</summary>
    [Test]
    public async Task Parts_of_one_variant_share_one_table()
    {
        var tokens = new Tokens();
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, EnvironmentValues.Empty.WithTheme(tokens.Theme));
        var before = tokens.Button.TablesBuilt;

        scene.Window.Mount(
            (setup, _) =>
            {
                var root = setup.AddBox(new Rect(0f, 0f, 64f, 48f), Color.Black);
                for (var i = 0; i < 20; i++)
                    setup.Style(root.AddBox(new Rect(i * 3f, 0f, 2f, 2f), Color.Black), tokens.Button, i % 2 == 0 ? Variants.Danger : Variants.Primary);

                return root;
            },
            0);

        await Assert.That(tokens.Button.TablesBuilt - before).IsEqualTo(2);
    }

    /// <summary>Checks that changing the Variant of a thousand Parts to ones already built allocates nothing.</summary>
    [Test]
    public async Task Changing_the_variant_of_a_thousand_parts_allocates_nothing()
    {
        var tokens = new Tokens();
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, EnvironmentValues.Empty.WithTheme(tokens.Theme));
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
        Switch(stylers, Variants.Danger, Variants.Primary);
        Switch(stylers, StyleVariant.Default, Variants.Danger);
        scene.RenderFrames();

        var before = GC.GetAllocatedBytesForCurrentThread();
        Switch(stylers, Variants.Primary, Variants.Danger);
        scene.RenderFrames();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(allocated).IsEqualTo(0L);
    }

    /// <summary>Helper: gives every Styler a Variant, in two rounds.</summary>
    /// <param name="stylers">The Stylers.</param>
    /// <param name="first">The Variant of the first round.</param>
    /// <param name="second">The Variant of the second round.</param>
    private static void Switch(List<PartStyler> stylers, StyleVariant first, StyleVariant second)
    {
        for (var i = 0; i < stylers.Count; i++)
            stylers[i].Variant = first;

        for (var i = 0; i < stylers.Count; i++)
            stylers[i].Variant = second;
    }

    /// <summary>Helper: names the colors of the last draw list in the order they are drawn.</summary>
    /// <param name="gpu">The backend that recorded the frame.</param>
    /// <returns>The names, separated by spaces.</returns>
    private static string Fills(RecordingGpuBackend gpu) => Name(gpu.LastFrame.Quads.ToArray().Select(static quad => quad.Color).ToArray());

    /// <summary>Helper: names colors.</summary>
    /// <param name="colors">The colors.</param>
    /// <returns>The names, separated by spaces.</returns>
    private static string Name(params Color[] colors) => string.Join(' ', colors.Select(static color => $"({color.R},{color.G},{color.B})"));

    /// <summary>Helper: the well-known Variants of a Component, as its author exposes them.</summary>
    private static class Variants
    {
        /// <summary>Gets the Variant for an action that deletes or destroys.</summary>
        public static StyleVariant Danger { get; } = new("danger");

        /// <summary>Gets the Variant for the main action.</summary>
        public static StyleVariant Primary { get; } = new("primary");
    }

    /// <summary>Helper: the Tokens, the Part Style of a Button-like Part with two Variants, and a Theme that styles both.</summary>
    private sealed class Tokens
    {
        /// <summary>Creates the Tokens, the Part Style and the Theme.</summary>
        public Tokens()
        {
            Registry = new TokenRegistry();
            var surface = Registry.Declare("color.surface", _idle, "The surface.");
            var surfaceHover = Registry.Declare("color.surface-hover", _hover, "The hovered surface.");
            var surfacePressed = Registry.Declare("color.surface-pressed", _pressed, "The pressed surface.");
            var radius = Registry.Declare("radius.md", 4f, "The radius.");
            var dangerSurface = Registry.Declare("button.danger.surface", Color.Black, "The surface of a danger Button.");
            var dangerHover = Registry.Declare("button.danger.surface-hover", Color.Black, "The hovered surface of a danger Button.");
            var primarySurface = Registry.Declare("button.primary.surface", Color.Black, "The surface of a primary Button.");
            Button = PartStyle.Create("Button.Root")
                .WithFill(surface)
                .WithFill(InteractionState.Hover, surfaceHover)
                .WithFill(InteractionState.Pressed, surfacePressed)
                .WithCornerRadius(radius)
                .WithVariant(Variants.Danger, variant => variant
                    .WithFill(dangerSurface)
                    .WithFill(InteractionState.Hover, dangerHover))
                .WithVariant(Variants.Primary, variant => variant.WithFill(primarySurface));
            Theme = Theme.Create(Registry)
                .With(dangerSurface, _danger)
                .With(dangerHover, _dangerHover)
                .With(primarySurface, _primary);
        }

        /// <summary>Gets the registry.</summary>
        public TokenRegistry Registry { get; }

        /// <summary>Gets the Part Style.</summary>
        public PartStyle Button { get; }

        /// <summary>Gets the Theme.</summary>
        public Theme Theme { get; }
    }
}
