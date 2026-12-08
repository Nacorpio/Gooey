using Gooey;
using Gooey.Components;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that Density scales the spacing Tokens a Theme marks, that a Theme can set a multiplier or explicit values per Density, and that a window or a subtree can choose its Density.</summary>
public sealed class DensityTests
{
    /// <summary>Checks that the built-in Densities are named, compared by name, and that the default one is normal.</summary>
    [Test]
    public async Task The_built_in_densities_are_compared_by_name_and_the_default_is_normal()
    {
        await Assert.That(Density.Normal.Name).IsEqualTo("normal");
        await Assert.That(default(Density)).IsEqualTo(Density.Normal);
        await Assert.That(new Density("compact")).IsEqualTo(Density.Compact);
        await Assert.That(Density.Roomy).IsNotEqualTo(Density.Compact);
        await Assert.That(() => new Density("")).Throws<ArgumentException>();
    }

    /// <summary>Checks that a Token marked for Density reads the normal value at normal, and scaled values at compact and roomy.</summary>
    [Test]
    public async Task A_marked_token_reads_the_normal_value_at_normal_and_scaled_values_otherwise()
    {
        var tokens = new Tokens();

        await Assert.That(tokens.Theme.Get(tokens.Gap, ThemeVariant.Light, Density.Normal)).IsEqualTo(8f);
        await Assert.That(tokens.Theme.Get(tokens.Gap, ThemeVariant.Light, Density.Compact)).IsEqualTo(6f);
        await Assert.That(tokens.Theme.Get(tokens.Gap, ThemeVariant.Light, Density.Roomy)).IsEqualTo(10f);
    }

    /// <summary>Checks that a Token that is not marked has the same value at every Density.</summary>
    [Test]
    public async Task A_token_that_is_not_marked_has_the_same_value_at_every_density()
    {
        var tokens = new Tokens();

        await Assert.That(tokens.Theme.Get(tokens.Border, ThemeVariant.Light, Density.Compact)).IsEqualTo(1f);
        await Assert.That(tokens.Theme.Get(tokens.Border, ThemeVariant.Light, Density.Roomy)).IsEqualTo(1f);
    }

    /// <summary>Checks that a marked Token never goes below its minimum, as hit targets must not at compact.</summary>
    [Test]
    public async Task A_marked_token_never_goes_below_its_minimum()
    {
        var tokens = new Tokens();

        await Assert.That(tokens.Theme.Get(tokens.Height, ThemeVariant.Light, Density.Normal)).IsEqualTo(28f);
        await Assert.That(tokens.Theme.Get(tokens.Height, ThemeVariant.Light, Density.Compact)).IsEqualTo(24f);
        await Assert.That(tokens.Theme.Get(tokens.Height, ThemeVariant.Light, Density.Roomy)).IsEqualTo(35f);
    }

    /// <summary>Checks that a Theme sets the multiplier of a Density, and that a Theme that inherits from it uses that multiplier too.</summary>
    [Test]
    public async Task A_theme_sets_the_multiplier_of_a_density_and_a_derived_theme_inherits_it()
    {
        var tokens = new Tokens();
        var tight = tokens.Theme.WithDensityScale(Density.Compact, 0.5f);
        var derived = tight.Derive().With(tokens.Gap, 16f);

        await Assert.That(tight.GetDensityScale(Density.Compact)).IsEqualTo(0.5f);
        await Assert.That(tight.Get(tokens.Gap, ThemeVariant.Light, Density.Compact)).IsEqualTo(4f);
        await Assert.That(derived.Get(tokens.Gap, ThemeVariant.Light, Density.Compact)).IsEqualTo(8f);
        await Assert.That(tokens.Theme.GetDensityScale(Density.Compact)).IsEqualTo(0.75f);
    }

    /// <summary>Checks that explicit values for a Density win over the multiplier, and that a Density without any falls back to the multiplier.</summary>
    [Test]
    public async Task Explicit_values_for_a_density_win_over_the_multiplier()
    {
        var tokens = new Tokens();
        var theme = tokens.Theme.With(Density.Compact, tokens.Gap, 5f);

        await Assert.That(theme.Get(tokens.Gap, ThemeVariant.Light, Density.Compact)).IsEqualTo(5f);
        await Assert.That(theme.Get(tokens.Gap, ThemeVariant.Light, Density.Roomy)).IsEqualTo(10f);
        await Assert.That(theme.Derive().Get(tokens.Gap, ThemeVariant.Light, Density.Compact)).IsEqualTo(5f);
    }

    /// <summary>Checks that Density combines with every Theme Variant.</summary>
    [Test]
    public async Task Density_combines_with_every_theme_variant()
    {
        var tokens = new Tokens();
        var theme = tokens.Theme.With(ThemeVariant.Dark, tokens.Gap, 12f);

        await Assert.That(theme.Get(tokens.Gap, ThemeVariant.Dark, Density.Compact)).IsEqualTo(9f);
        await Assert.That(theme.Get(tokens.Gap, ThemeVariant.Light, Density.Compact)).IsEqualTo(6f);
    }

    /// <summary>Checks that a multiplier must be a positive number, and that a value of the wrong Theme or type is refused with a message that names the Token.</summary>
    [Test]
    public async Task A_bad_multiplier_or_value_is_refused()
    {
        var tokens = new Tokens();

        await Assert.That(() => tokens.Theme.WithDensityScale(Density.Compact, 0f)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => tokens.Theme.WithDensityScale(Density.Compact, float.NaN)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => tokens.Theme.With(Density.Compact, (IToken)tokens.Gap, "wide")).Throws<ArgumentException>();
        await Assert.That(() => tokens.Registry.ScaleWithDensity(tokens.Gap)).Throws<InvalidOperationException>();
    }

    /// <summary>Checks that a Component reads the Density of its window, and the normal value where none is provided.</summary>
    [Test]
    public async Task A_component_reads_the_density_of_its_window_and_normal_without_one()
    {
        var tokens = new Tokens();

        await Assert.That(Read(tokens, EnvironmentValues.Empty.WithTheme(tokens.Theme).WithDensity(Density.Compact))).IsEqualTo(6f);
        await Assert.That(Read(tokens, EnvironmentValues.Empty.WithTheme(tokens.Theme).WithDensity(Density.Roomy))).IsEqualTo(10f);
        await Assert.That(Read(tokens, EnvironmentValues.Empty.WithTheme(tokens.Theme))).IsEqualTo(8f);
    }

    /// <summary>Checks that a subtree can have its own Density, as a compact list in a normal window.</summary>
    [Test]
    public async Task A_subtree_can_have_its_own_density()
    {
        var tokens = new Tokens();
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, EnvironmentValues.Empty.WithTheme(tokens.Theme).WithDensity(Density.Normal));
        var gaps = new List<float>();

        scene.Window.Mount(static (setup, state) => Record(setup, state.Tokens, state.Gaps), (Tokens: tokens, Gaps: gaps));
        scene.Window.Mount(
            static (setup, state) =>
            {
                setup.ProvideDensity(Density.Compact);
                var box = setup.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);
                box.Mount(static (inner, state) => Record(inner, state.Tokens, state.Gaps), state);

                return box;
            },
            (Tokens: tokens, Gaps: gaps));
        scene.Window.Mount(static (setup, state) => Record(setup, state.Tokens, state.Gaps), (Tokens: tokens, Gaps: gaps));

        await Assert.That(string.Join(' ', gaps)).IsEqualTo("8 6 8");
    }

    /// <summary>Checks that changing the Density of a window moves what follows a marked Token, in one layout, without running the Component again.</summary>
    [Test]
    public async Task Changing_the_density_moves_what_follows_a_marked_token_without_running_the_component_again()
    {
        var tokens = new Tokens();
        var density = new Signal<Density>(Density.Normal);
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, EnvironmentValues.Empty.WithTheme(tokens.Theme).WithDensity(density));
        var runs = 0;

        scene.Window.Mount(
            (setup, _) =>
            {
                runs++;
                var column = setup.AddBox(new Rect(0f, 0f, 32f, 64f), Color.Black);
                column.Layout = new StackLayout { Gap = setup.Read(tokens.Gap) };
                setup.Watch(tokens.Gap).Subscribe(new System.Runtime.CompilerServices.StrongBox<Box>(column), static (target, gap) => target.Value.Layout = new StackLayout { Gap = gap });
                column.AddBox(new Rect(0f, 0f, 8f, 8f), Color.White);
                column.AddBox(new Rect(0f, 0f, 8f, 8f), Color.White);

                return column;
            },
            0);
        scene.RenderFrames();
        var normal = SecondChildTop(gpu);
        density.Value = Density.Compact;
        scene.RenderFrames();
        var compact = SecondChildTop(gpu);
        density.Value = Density.Roomy;
        scene.RenderFrames();

        await Assert.That(normal).IsEqualTo(16f);
        await Assert.That(compact).IsEqualTo(14f);
        await Assert.That(SecondChildTop(gpu)).IsEqualTo(18f);
        await Assert.That(runs).IsEqualTo(1);
    }

    /// <summary>Checks that once the Tokens are read, changing the Density of 2,000 watching Elements allocates nothing.</summary>
    [Test]
    public async Task Changing_the_density_of_two_thousand_watching_elements_allocates_nothing()
    {
        var tokens = new Tokens();
        var density = new Signal<Density>(Density.Normal);
        using var scene = new FakeFontScene(new RecordingGpuBackend(), EnvironmentValues.Empty.WithTheme(tokens.Theme).WithDensity(density));
        scene.Window.Mount(
            (setup, _) =>
            {
                var root = setup.AddBox(new Rect(0f, 0f, 64f, 48f), Color.Black);
                for (var i = 0; i < 2000; i++)
                {
                    var gap = new float[1];
                    setup.Watch(tokens.Gap).Subscribe(gap, static (gap, value) => gap[0] = value);
                }

                return root;
            },
            0);
        density.Value = Density.Compact;
        density.Value = Density.Roomy;
        density.Value = Density.Normal;

        var before = GC.GetAllocatedBytesForCurrentThread();
        density.Value = Density.Compact;
        density.Value = Density.Roomy;
        density.Value = Density.Normal;
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(bytes).IsEqualTo(0L);
    }

    /// <summary>Checks that the Gooey Theme scales its spacing and control heights, and leaves hit targets, borders and the focus ring alone.</summary>
    [Test]
    public async Task The_gooey_theme_scales_spacing_and_leaves_hit_targets_borders_and_the_focus_ring_alone()
    {
        var theme = GooeyTheme.Theme;
        float At(Token<float> token, Density density) => theme.Get(token, ThemeVariant.Light, density);

        await Assert.That(At(GooeyTokens.Space4, Density.Normal)).IsEqualTo(8f);
        await Assert.That(At(GooeyTokens.Space4, Density.Compact)).IsEqualTo(6f);
        await Assert.That(At(GooeyTokens.Space4, Density.Roomy)).IsEqualTo(10f);
        await Assert.That(At(GooeyTokens.SizeControlHeight, Density.Compact)).IsGreaterThanOrEqualTo(At(GooeyTokens.SizeHitTargetMinimum, Density.Compact));
        await Assert.That(At(GooeyTokens.SizeHitTargetMinimum, Density.Compact)).IsEqualTo(24f);
        await Assert.That(At(GooeyTokens.SizeBorderWidth, Density.Compact)).IsEqualTo(1f);
        await Assert.That(At(GooeyTokens.SizeFocusRingWidth, Density.Compact)).IsEqualTo(2f);
    }

    /// <summary>Helper: reads the gap in a Component of a window with an Environment.</summary>
    /// <param name="tokens">The Tokens and Theme.</param>
    /// <param name="environment">The Environment of the window.</param>
    /// <returns>The value that was read.</returns>
    private static float Read(Tokens tokens, EnvironmentValues environment)
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend(), environment);
        var gaps = new List<float>();
        scene.Window.Mount(static (setup, state) => Record(setup, state.Tokens, state.Gaps), (Tokens: tokens, Gaps: gaps));

        return gaps[0];
    }

    /// <summary>Helper: records the gap a Component reads, and adds a Box.</summary>
    /// <param name="setup">The setup.</param>
    /// <param name="tokens">The Tokens.</param>
    /// <param name="gaps">Collects the gaps.</param>
    /// <returns>The Box.</returns>
    private static Element Record(ComponentSetup setup, Tokens tokens, List<float> gaps)
    {
        gaps.Add(setup.Read(tokens.Gap));

        return setup.AddBox(new Rect(0f, 0f, 1f, 1f), Color.Black);
    }

    /// <summary>Helper: the top of the second quad that was drawn below the root.</summary>
    /// <param name="gpu">The recording backend.</param>
    /// <returns>The top.</returns>
    private static float SecondChildTop(RecordingGpuBackend gpu) => gpu.LastFrame.Quads.ToArray()[2].Bounds.Y;

    /// <summary>Helper: Tokens and a Theme for the tests.</summary>
    private sealed class Tokens
    {
        /// <summary>Creates a registry with a gap and a height that follow Density, and a border that does not.</summary>
        public Tokens()
        {
            Registry = new TokenRegistry();
            Gap = Registry.Declare("space.4", 8f, "The gap.");
            var minimum = Registry.Declare("size.hit-target-minimum", 24f, "The least size of a hit target.");
            Height = Registry.Declare("size.control-height", 28f, "The height of a control.");
            Border = Registry.Declare("size.border-width", 1f, "The border width.");
            Registry.ScaleWithDensity(Gap);
            Registry.ScaleWithDensity(Height, minimum);
            Theme = Theme.Create(Registry);
        }

        /// <summary>Gets the registry.</summary>
        public TokenRegistry Registry { get; }

        /// <summary>Gets the gap Token.</summary>
        public Token<float> Gap { get; }

        /// <summary>Gets the height Token.</summary>
        public Token<float> Height { get; }

        /// <summary>Gets the border Token.</summary>
        public Token<float> Border { get; }

        /// <summary>Gets the Theme.</summary>
        public Theme Theme { get; }
    }
}
