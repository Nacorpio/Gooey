using Gooey.Platform;
using Gooey;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that a Token is declared once, that a Component reads it, and that a Box is drawn in its value.</summary>
public sealed class TokenTests
{
    /// <summary>Checks that a declared Token keeps its name, its default and its description, and that the registry lists it.</summary>
    [Test]
    public async Task A_declared_token_keeps_its_name_default_and_description_and_is_listed()
    {
        var registry = new TokenRegistry();
        var accent = new Color(0.1f, 0.4f, 0.8f);

        var token = registry.Declare("color.accent", accent, "The color of the one accent.");

        await Assert.That(token.Name).IsEqualTo("color.accent");
        await Assert.That(token.Default).IsEqualTo(accent);
        await Assert.That(token.Description).IsEqualTo("The color of the one accent.");
        await Assert.That(string.Join(' ', registry.Tokens.Select(static t => t.Name))).IsEqualTo("color.accent");
        await Assert.That(registry.Tokens[0].ValueType).IsEqualTo(typeof(Color));
        await Assert.That(registry.Tokens[0].DefaultValue).IsEqualTo(accent);
    }

    /// <summary>Checks that the registry holds Tokens of every kind a Theme sets.</summary>
    [Test]
    public async Task Tokens_can_hold_a_color_a_length_a_duration_a_font_and_a_number()
    {
        var registry = new TokenRegistry();

        registry.Declare("color.text", Color.Black, "Text.");
        registry.Declare("space.2", 8f, "A length.");
        registry.Declare("motion.fast", TimeSpan.FromMilliseconds(100), "A duration.");
        registry.Declare("font.body", new Font("Segoe UI", 14f), "The body font.");
        registry.Declare("opacity.disabled", 0.4, "A number.");

        await Assert.That(registry.Tokens.Count).IsEqualTo(5);
    }

    /// <summary>Checks that declaring a second Token with a name that is taken fails, with a message that names the Token.</summary>
    [Test]
    public async Task Declaring_a_name_twice_fails_and_names_the_token()
    {
        var registry = new TokenRegistry();
        registry.Declare("color.accent", Color.Black, "First.");

        var error = await Assert.That(() => registry.Declare("color.accent", Color.White, "Second.")).Throws<ArgumentException>();

        await Assert.That(error!.Message).Contains("color.accent");
        await Assert.That(registry.Tokens.Count).IsEqualTo(1);
    }

    /// <summary>Checks that a name must be lowercase, dotted and without spaces, as it is a public contract.</summary>
    [Test]
    [Arguments("")]
    [Arguments("Color.Accent")]
    [Arguments("color accent")]
    [Arguments("color..accent")]
    [Arguments(".accent")]
    [Arguments("accent.")]
    public async Task A_name_that_is_not_lowercase_and_dotted_is_refused(string name)
    {
        var registry = new TokenRegistry();

        await Assert.That(() => registry.Declare(name, Color.Black, "A Token.")).Throws<ArgumentException>();
    }

    /// <summary>Checks that a Component gets the default of a Token that nothing sets.</summary>
    [Test]
    public async Task A_component_gets_the_default_of_a_token_nothing_sets_and_draws_it()
    {
        var gpu = new RecordingGpuBackend();
        var accent = new Color(0.25f, 0.5f, 0.75f);
        var token = new TokenRegistry().Declare("color.accent", accent, "The accent.");
        using var scene = new Scene(gpu);

        scene.Window.Mount(static (setup, token) => setup.AddBox(new Rect(0f, 0f, 8f, 8f), setup.Read(token)), token);
        scene.RenderFrames();
        var quads = gpu.LastFrame.Quads.ToArray();

        await Assert.That(quads.Length).IsEqualTo(1);
        await Assert.That(quads[0].Color).IsEqualTo(accent);
    }

    /// <summary>Checks that reading a Token after the Component is mounted allocates nothing.</summary>
    [Test]
    public async Task Reading_a_token_after_the_component_is_mounted_allocates_nothing()
    {
        var token = new TokenRegistry().Declare("opacity.disabled", 0.4, "A number.");
        var gpu = new RecordingGpuBackend();
        using var scene = new Scene(gpu);
        ComponentSetup? kept = null;
        scene.Window.Mount(
            (setup, _) =>
            {
                kept = setup;

                return setup.AddBox(new Rect(0f, 0f, 1f, 1f), Color.Black);
            },
            0);
        Read(kept!, token, 8);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var sum = Read(kept!, token, 10_000);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(Math.Round(sum)).IsEqualTo(4_000.0);
        await Assert.That(allocated).IsEqualTo(0L);
    }

    /// <summary>Checks that a Component reads the value that the Theme of its window sets.</summary>
    [Test]
    public async Task A_component_reads_the_value_the_theme_of_its_window_sets()
    {
        var gpu = new RecordingGpuBackend();
        var registry = new TokenRegistry();
        var accent = registry.Declare("color.accent", Color.Black, "The accent.");
        var green = new Color(0f, 1f, 0f);
        using var scene = new Scene(gpu, EnvironmentValues.Empty.With(Theme.Create(registry).With(accent, green)));

        scene.Window.Mount(static (setup, token) => setup.AddBox(new Rect(0f, 0f, 8f, 8f), setup.Read(token)), accent);
        scene.RenderFrames();
        var quads = gpu.LastFrame.Quads.ToArray();

        await Assert.That(quads.Length).IsEqualTo(1);
        await Assert.That(quads[0].Color).IsEqualTo(green);
    }

    /// <summary>Checks that overriding one Token changes only the Elements that read it.</summary>
    [Test]
    public async Task Overriding_one_token_changes_only_the_elements_that_read_it()
    {
        var registry = new TokenRegistry();
        var accent = registry.Declare("color.accent", Color.Black, "The accent.");
        var surface = registry.Declare("color.surface", Color.White, "The surface.");
        var baseTheme = Theme.Create(registry);
        var red = new Color(1f, 0f, 0f);

        var before = Draw(registry, baseTheme, accent, surface);
        var after = Draw(registry, baseTheme.Derive().With(accent, red), accent, surface);

        await Assert.That(before).IsEqualTo("(0,0,0) (1,1,1)");
        await Assert.That(after).IsEqualTo("(1,0,0) (1,1,1)");
    }

    /// <summary>Checks that a Component with no Theme in its Environment gets the default of a Token, without failing.</summary>
    [Test]
    public async Task A_component_reads_a_default_where_the_environment_holds_no_theme()
    {
        var registry = new TokenRegistry();
        var accent = registry.Declare("color.accent", new Color(0.5f, 0.5f, 0.5f), "The accent.");
        var surface = registry.Declare("color.surface", Color.White, "The surface.");

        var drawn = Draw(registry, null, accent, surface);

        await Assert.That(drawn).IsEqualTo("(0.5,0.5,0.5) (1,1,1)");
    }

    /// <summary>Checks that reading a Token through a Theme in the Environment allocates nothing after the Component is mounted.</summary>
    [Test]
    public async Task Reading_through_a_theme_in_the_environment_allocates_nothing()
    {
        var registry = new TokenRegistry();
        var radius = registry.Declare("radius.md", 6f, "The radius.");
        var gpu = new RecordingGpuBackend();
        using var scene = new Scene(gpu, EnvironmentValues.Empty.With(Theme.Create(registry).Derive().With(radius, 10f)));
        ComponentSetup? kept = null;
        scene.Window.Mount(
            (setup, _) =>
            {
                kept = setup;

                return setup.AddBox(new Rect(0f, 0f, 1f, 1f), Color.Black);
            },
            0);
        Read(kept!, radius, 8);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var sum = Read(kept!, radius, 10_000);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(sum).IsEqualTo(100_000f);
        await Assert.That(allocated).IsEqualTo(0L);
    }

    /// <summary>Helper: draws two Boxes, one in each color Token, in a window with a Theme.</summary>
    /// <param name="registry">The registry of the Tokens.</param>
    /// <param name="theme">The Theme the window provides, or <see langword="null"/> for none.</param>
    /// <param name="first">The Token of the first Box.</param>
    /// <param name="second">The Token of the second Box.</param>
    /// <returns>The colors of the Boxes in drawing order, as <c>(r,g,b)</c> separated by a space.</returns>
    private static string Draw(TokenRegistry registry, Theme? theme, Token<Color> first, Token<Color> second)
    {
        var gpu = new RecordingGpuBackend();
        using var scene = new Scene(gpu, theme is null ? null : EnvironmentValues.Empty.With(theme));

        scene.Window.Mount(static (setup, token) => setup.AddBox(new Rect(0f, 0f, 8f, 8f), setup.Read(token)), first);
        scene.Window.Mount(static (setup, token) => setup.AddBox(new Rect(8f, 0f, 8f, 8f), setup.Read(token)), second);
        scene.RenderFrames();

        return string.Join(' ', gpu.LastFrame.Quads.ToArray().Select(static quad => $"({quad.Color.R},{quad.Color.G},{quad.Color.B})"));
    }

    /// <summary>Helper: reads a number Token over and over.</summary>
    /// <param name="setup">The setup to read through.</param>
    /// <param name="token">The Token.</param>
    /// <param name="times">The number of reads.</param>
    /// <returns>The sum of the values read.</returns>
    private static float Read(ComponentSetup setup, Token<float> token, int times)
    {
        var sum = 0f;
        for (var i = 0; i < times; i++)
            sum += setup.Read(token);

        return sum;
    }

    /// <summary>Helper: reads a Token over and over.</summary>
    /// <param name="setup">The setup to read through.</param>
    /// <param name="token">The Token.</param>
    /// <param name="times">The number of reads.</param>
    /// <returns>The sum of the values read.</returns>
    private static double Read(ComponentSetup setup, Token<double> token, int times)
    {
        var sum = 0.0;
        for (var i = 0; i < times; i++)
            sum += setup.Read(token);

        return sum;
    }

    /// <summary>A decoder for platforms without one, which these tests do not need.</summary>
    private sealed class NoPictures : IPictureDecoder
    {
        /// <inheritdoc/>
        public Picture Decode(ReadOnlySpan<byte> encoded) => throw new NotSupportedException("These tests decode no pictures.");
    }

    /// <summary>A window over a recording backend and fake fonts, which also runs where Windows fonts do not exist.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>The platform of the window.</summary>
        private readonly HeadlessPlatform _platform;

        /// <summary>Opens a window of 64 by 48 pixels.</summary>
        /// <param name="gpu">The backend the window renders with.</param>
        /// <param name="environment">The values the app provides to the window, or <see langword="null"/> for none.</param>
        public Scene(RecordingGpuBackend gpu, EnvironmentValues? environment = null)
        {
            _platform = new HeadlessPlatform { Fonts = new FakeFontSystem(), PictureDecoder = new NoPictures() };
            Window = new Window(_platform, gpu, new WindowOptions("Tokens", new PixelSize(64, 48)) { Environment = environment ?? EnvironmentValues.Empty });
        }

        /// <summary>Gets the window.</summary>
        public Window Window { get; }

        /// <summary>Runs the requested frame and waits until it is presented.</summary>
        public void RenderFrames()
        {
            _platform.RunPendingFrames();
            Window.Flush();
        }

        /// <inheritdoc/>
        public void Dispose() => Window.Dispose();
    }
}
