using Gooey;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that switching the Theme Variant restyles only what changes, and that a subtree can have its own Theme and Variant.</summary>
public sealed class ThemeSwitchingTests
{
    /// <summary>The surface color in light.</summary>
    private static readonly Color _white = new(1f, 1f, 1f);

    /// <summary>The surface color in dark.</summary>
    private static readonly Color _ink = new(0.1f, 0.1f, 0.1f);

    /// <summary>An accent that the HUD Theme sets.</summary>
    private static readonly Color _gold = new(1f, 0.8f, 0f);

    /// <summary>Checks that writing the Variant restyles the Elements that follow a Token, without running the Component again.</summary>
    [Test]
    public async Task Switching_the_variant_restyles_the_elements_that_follow_a_token_without_running_the_component_again()
    {
        var tokens = new Tokens();
        var variant = new Signal<ThemeVariant>(ThemeVariant.Light);
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, EnvironmentValues.Empty.WithTheme(tokens.Theme).WithThemeVariant(variant));
        var runs = 0;

        scene.Window.Mount(
            (setup, _) =>
            {
                runs++;
                var box = setup.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);
                box.BindFill(setup.Watch(tokens.Surface));

                return box;
            },
            0);
        scene.RenderFrames();
        var light = Fills(gpu);
        variant.Value = ThemeVariant.Dark;
        scene.RenderFrames();

        await Assert.That(light).IsEqualTo(Name(_white));
        await Assert.That(Fills(gpu)).IsEqualTo(Name(_ink));
        await Assert.That(runs).IsEqualTo(1);
    }

    /// <summary>Checks that switching the Variant notifies only what a Token changes for, so Elements that read an unchanged Token are not redrawn.</summary>
    [Test]
    public async Task Switching_the_variant_notifies_only_the_tokens_whose_value_changes()
    {
        var tokens = new Tokens();
        var variant = new Signal<ThemeVariant>(ThemeVariant.Light);
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, EnvironmentValues.Empty.WithTheme(tokens.Theme).WithThemeVariant(variant));
        var surfaceWrites = new Counter();
        var accentWrites = new Counter();

        scene.Window.Mount(
            (setup, _) =>
            {
                setup.Watch(tokens.Surface).Subscribe(surfaceWrites, static (counter, _) => counter.Count++);
                setup.Watch(tokens.Accent).Subscribe(accentWrites, static (counter, _) => counter.Count++);

                return setup.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);
            },
            0);
        variant.Value = ThemeVariant.Dark;

        await Assert.That(surfaceWrites.Count).IsEqualTo(1);
        await Assert.That(accentWrites.Count).IsEqualTo(0);
    }

    /// <summary>Checks that a Component reads the value of the Variant that is active, and that the window reads light when no Variant is provided.</summary>
    [Test]
    public async Task A_read_gives_the_value_of_the_active_variant_and_light_without_one()
    {
        var tokens = new Tokens();
        var dark = EnvironmentValues.Empty.WithTheme(tokens.Theme).WithThemeVariant(ThemeVariant.Dark);
        var none = EnvironmentValues.Empty.WithTheme(tokens.Theme);

        await Assert.That(ReadSurface(tokens, dark)).IsEqualTo(_ink);
        await Assert.That(ReadSurface(tokens, none)).IsEqualTo(_white);
    }

    /// <summary>Checks that a subtree can have its own Variant, whatever the app uses.</summary>
    [Test]
    public async Task A_subtree_can_have_its_own_variant()
    {
        var tokens = new Tokens();
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, EnvironmentValues.Empty.WithTheme(tokens.Theme).WithThemeVariant(ThemeVariant.Light));

        scene.Window.Mount(static (setup, tokens) => setup.AddBox(new Rect(0f, 0f, 8f, 8f), setup.Read(tokens.Surface)), tokens);
        scene.Window.Mount(
            static (setup, tokens) =>
            {
                setup.ProvideThemeVariant(ThemeVariant.Dark);
                var box = setup.AddBox(new Rect(8f, 0f, 8f, 8f), setup.Read(tokens.Surface));
                box.Mount(static (inner, tokens) => inner.AddBox(new Rect(9f, 0f, 1f, 1f), inner.Read(tokens.Surface)), tokens);

                return box;
            },
            tokens);
        scene.Window.Mount(static (setup, tokens) => setup.AddBox(new Rect(16f, 0f, 8f, 8f), setup.Read(tokens.Surface)), tokens);
        scene.RenderFrames();

        await Assert.That(Fills(gpu)).IsEqualTo(Name(_white, _ink, _ink, _white));
    }

    /// <summary>Checks that two sibling subtrees with different Themes draw their own, and a Component outside both draws the app's.</summary>
    [Test]
    public async Task Sibling_subtrees_with_different_themes_each_draw_their_own()
    {
        var tokens = new Tokens();
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, EnvironmentValues.Empty.WithTheme(tokens.Theme));

        scene.Window.Mount(static (setup, tokens) => setup.AddBox(new Rect(0f, 0f, 8f, 8f), setup.Read(tokens.Accent)), tokens);
        scene.Window.Mount(
            static (setup, tokens) =>
            {
                setup.ProvideTheme(theme => theme.Derive().With(tokens.Accent, _gold));

                return setup.AddBox(new Rect(8f, 0f, 8f, 8f), setup.Read(tokens.Accent));
            },
            tokens);
        scene.Window.Mount(
            static (setup, tokens) =>
            {
                setup.ProvideTheme(Theme.Create(tokens.Registry).With(tokens.Accent, _ink));

                return setup.AddBox(new Rect(16f, 0f, 8f, 8f), setup.Read(tokens.Accent));
            },
            tokens);
        scene.Window.Mount(static (setup, tokens) => setup.AddBox(new Rect(24f, 0f, 8f, 8f), setup.Read(tokens.Accent)), tokens);
        scene.RenderFrames();

        await Assert.That(Fills(gpu)).IsEqualTo(Name(Color.Black, _gold, _ink, Color.Black));
    }

    /// <summary>Checks that a scoped Theme follows the enclosing Theme where it inherits, and not where it overrides.</summary>
    [Test]
    public async Task A_scoped_theme_follows_the_enclosing_theme_where_it_inherits_and_not_where_it_overrides()
    {
        var tokens = new Tokens();
        var app = new Signal<Theme>(tokens.Theme);
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, EnvironmentValues.Empty.WithTheme(app));

        scene.Window.Mount(
            static (setup, tokens) =>
            {
                setup.ProvideTheme(theme => theme.Derive().With(tokens.Accent, _gold));
                var box = setup.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);
                box.BindFill(setup.Watch(tokens.Accent));
                box.AddBox(new Rect(1f, 0f, 1f, 1f), Color.Black).BindFill(setup.Watch(tokens.Border));

                return box;
            },
            tokens);
        scene.RenderFrames();
        var before = Fills(gpu);
        app.Value = tokens.Theme.Derive().With(tokens.Accent, _ink).With(tokens.Border, _ink);
        scene.RenderFrames();

        await Assert.That(before).IsEqualTo(Name(_gold, Color.Black));
        await Assert.That(Fills(gpu)).IsEqualTo(Name(_gold, _ink));
    }

    /// <summary>Checks that a scoped Theme made from the enclosing one fails, with a clear message, where nothing encloses it.</summary>
    [Test]
    public async Task A_scoped_theme_made_from_an_enclosing_one_fails_where_there_is_none()
    {
        var tokens = new Tokens();
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu);

        var error = await Assert
            .That(() => scene.Window.Mount(static (setup, tokens) =>
            {
                setup.ProvideTheme(theme => theme.Derive());

                return setup.AddBox(new Rect(0f, 0f, 1f, 1f), Color.Black);
            }, tokens))
            .Throws<InvalidOperationException>();

        await Assert.That(error!.Message).Contains("WithTheme");
    }

    /// <summary>Helper: reads the surface in a Component that runs in a window with an Environment.</summary>
    /// <param name="tokens">The Tokens and Theme.</param>
    /// <param name="environment">The Environment of the window.</param>
    /// <returns>The value that was read.</returns>
    private static Color ReadSurface(Tokens tokens, EnvironmentValues environment)
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend(), environment);
        var read = Color.Black;
        scene.Window.Mount(
            (setup, _) =>
            {
                read = setup.Read(tokens.Surface);

                return setup.AddBox(new Rect(0f, 0f, 1f, 1f), Color.Black);
            },
            0);

        return read;
    }

    /// <summary>Helper: names the colors of the last draw list in the order they are drawn.</summary>
    /// <param name="gpu">The backend that recorded the frame.</param>
    /// <returns>The names, separated by spaces.</returns>
    private static string Fills(RecordingGpuBackend gpu) => Name(gpu.LastFrame.Quads.ToArray().Select(static quad => quad.Color).ToArray());

    /// <summary>Helper: names colors.</summary>
    /// <param name="colors">The colors.</param>
    /// <returns>The names, separated by spaces.</returns>
    private static string Name(params Color[] colors) => string.Join(' ', colors.Select(static color => $"({color.R},{color.G},{color.B})"));

    /// <summary>Helper: a count that a subscription raises.</summary>
    private sealed class Counter
    {
        /// <summary>Gets or sets the number of changes seen.</summary>
        public int Count { get; set; }
    }

    /// <summary>Helper: the Tokens of the tests and a Theme that sets them for light and dark.</summary>
    private sealed class Tokens
    {
        /// <summary>Creates the Tokens and the Theme.</summary>
        public Tokens()
        {
            Registry = new TokenRegistry();
            Surface = Registry.Declare("color.surface", Color.Black, "The surface.");
            Accent = Registry.Declare("color.accent", Color.Black, "The accent.");
            Border = Registry.Declare("color.border", Color.Black, "The border.");
            Theme = Theme.Create(Registry)
                .With(ThemeVariant.Light, Surface, _white)
                .With(ThemeVariant.Dark, Surface, _ink);
        }

        /// <summary>Gets the registry.</summary>
        public TokenRegistry Registry { get; }

        /// <summary>Gets the surface Token, which is white in light and near black in dark.</summary>
        public Token<Color> Surface { get; }

        /// <summary>Gets the accent Token, which is black in every Variant.</summary>
        public Token<Color> Accent { get; }

        /// <summary>Gets the border Token, which is black in every Variant.</summary>
        public Token<Color> Border { get; }

        /// <summary>Gets the Theme.</summary>
        public Theme Theme { get; }
    }
}
