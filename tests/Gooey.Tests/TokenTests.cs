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
        public Scene(RecordingGpuBackend gpu)
        {
            _platform = new HeadlessPlatform { Fonts = new FakeFontSystem(), PictureDecoder = new NoPictures() };
            Window = new Window(_platform, gpu, new WindowOptions("Tokens", new PixelSize(64, 48)));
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
