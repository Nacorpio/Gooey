using Gooey;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that saving a Theme file restyles a running window, and that an invalid file keeps the last valid Theme.</summary>
[NotInParallel]
public sealed class ThemeFileWatcherTests
{
    /// <summary>The accent in the first version of the file.</summary>
    private const string FirstAccent = "#336699";

    /// <summary>The accent in the second version of the file.</summary>
    private const string SecondAccent = "#cc3300";

    /// <summary>The longest a test waits for a reload, in milliseconds.</summary>
    private const int TimeoutMilliseconds = 10_000;

    /// <summary>Checks that saving the file gives the window the new colors, and that Elements whose Tokens did not change are not notified.</summary>
    [Test]
    public async Task Saving_the_file_restyles_the_window_and_notifies_only_what_changed()
    {
        using var folder = new TempFolder();
        var registry = new TokenRegistry();
        var accent = registry.Declare("color.accent", Color.Black, "The accent.");
        var radius = registry.Declare("radius.md", 6f, "The radius.");
        var loader = new ThemeLoader(registry);
        folder.Write(Json(FirstAccent, 6));
        var theme = new Signal<Theme>(loader.Load(File.ReadAllText(folder.File)).Theme);
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, EnvironmentValues.Empty.WithTheme(theme));
        var radiusWrites = 0;
        scene.Window.Mount(
            (setup, _) =>
            {
                setup.Watch(radius).Subscribe(this, (_, _) => radiusWrites++);

                var box = setup.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);
                box.BindFill(setup.Watch(accent));

                return box;
            },
            0);
        scene.RenderFrames();
        using var watcher = ThemeFileWatcher.Watch(folder.File, loader, theme);

        folder.Write(Json(SecondAccent, 6));
        var seen = WaitForFill(scene, gpu, CssColor.ParseColor(SecondAccent));

        await Assert.That(watcher).IsNotNull();
        await Assert.That(seen).IsTrue();
        await Assert.That(radiusWrites).IsEqualTo(0);
    }

    /// <summary>Checks that an invalid file keeps the last valid Theme and reports the Token, and that the next valid save applies.</summary>
    [Test]
    public async Task An_invalid_file_keeps_the_last_valid_theme_and_reports_the_token()
    {
        using var folder = new TempFolder();
        var registry = new TokenRegistry();
        var accent = registry.Declare("color.accent", Color.Black, "The accent.");
        var loader = new ThemeLoader(registry);
        folder.Write("""{ "tokens": { "color.accent": "#336699" } }""");
        var theme = new Signal<Theme>(loader.Load(File.ReadAllText(folder.File)).Theme);
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu, EnvironmentValues.Empty.WithTheme(theme));
        scene.Window.Mount(
            static (setup, accent) =>
            {
                var box = setup.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);
                box.BindFill(setup.Watch(accent));

                return box;
            },
            accent);
        scene.RenderFrames();
        var reports = new List<string>();
        void Collect(string message)
        {
            lock (reports)
                reports.Add(message);
        }

        StyleDiagnostics.Reported += Collect;
        try
        {
            using var watcher = ThemeFileWatcher.Watch(folder.File, loader, theme);

            folder.Write("""{ "tokens": { "color.accnt": "#cc3300" } }""");
            WaitFor(() => { lock (reports) return reports.Any(static m => m.Contains("color.accnt")); });
            scene.RenderFrames();
            var keptFill = Fill(gpu);
            folder.Write("""{ "tokens": { "color.accent": "#cc3300" } }""");
            var seen = WaitForFill(scene, gpu, CssColor.ParseColor("#cc3300"));

            string[] snapshot;
            lock (reports)
                snapshot = [.. reports];
            await Assert.That(keptFill).IsEqualTo(CssColor.ParseColor("#336699"));
            await Assert.That(snapshot.Any(static m => m.Contains("color.accnt"))).IsTrue();
            await Assert.That(seen).IsTrue();
        }
        finally
        {
            StyleDiagnostics.Reported -= Collect;
        }
    }

    /// <summary>Helper: writes the Theme document that sets an accent and a radius.</summary>
    /// <param name="accent">The accent as CSS text.</param>
    /// <param name="radius">The radius.</param>
    /// <returns>The JSON text.</returns>
    private static string Json(string accent, int radius) => $$"""{ "tokens": { "color.accent": "{{accent}}", "radius.md": {{radius}} } }""";

    /// <summary>Helper: renders frames until the Box has a fill, or the wait ends.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="gpu">The recording backend.</param>
    /// <param name="expected">The fill to wait for.</param>
    /// <returns><see langword="true"/> when the fill was seen.</returns>
    private static bool WaitForFill(FakeFontScene scene, RecordingGpuBackend gpu, Color expected) =>
        WaitFor(() =>
        {
            scene.RenderFrames();

            return Fill(gpu) == expected;
        });

    /// <summary>Helper: waits for a condition.</summary>
    /// <param name="condition">The condition.</param>
    /// <returns><see langword="true"/> when it held before the wait ended.</returns>
    private static bool WaitFor(Func<bool> condition)
    {
        var until = Environment.TickCount64 + TimeoutMilliseconds;
        while (Environment.TickCount64 < until)
        {
            if (condition())
                return true;

            Thread.Sleep(20);
        }

        return false;
    }

    /// <summary>Helper: the fill of the first quad of the last frame.</summary>
    /// <param name="gpu">The recording backend.</param>
    /// <returns>The color.</returns>
    private static Color Fill(RecordingGpuBackend gpu) => gpu.LastFrame.Quads.ToArray()[0].Color;

    /// <summary>Helper: a folder with a Theme file that is removed afterwards.</summary>
    private sealed class TempFolder : IDisposable
    {
        /// <summary>The folder.</summary>
        private readonly string _path = Directory.CreateTempSubdirectory("gooey-theme").FullName;

        /// <summary>Gets the path of the Theme file.</summary>
        public string File => Path.Combine(_path, "test.theme.json");

        /// <summary>Writes the Theme file.</summary>
        /// <param name="text">The text.</param>
        public void Write(string text) => System.IO.File.WriteAllText(File, text);

        /// <inheritdoc/>
        public void Dispose() => Directory.Delete(_path, recursive: true);
    }
}
