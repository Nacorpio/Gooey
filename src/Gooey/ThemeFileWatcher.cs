namespace Gooey;

/// <summary>Reloads a Theme file when it is saved, so a running window is restyled without a restart (ADR-0014).</summary>
/// <remarks>
/// <para>
/// A watcher exists only where <see cref="HotReload.IsSupported"/> is <see langword="true"/>, which is a <c>Debug</c> build.
/// <see cref="Watch"/> returns <see langword="null"/> in any other build, creates no file watcher, and trimming and
/// NativeAOT remove the code that would.
/// </para>
/// <para>
/// A save is loaded with the <see cref="ThemeLoader"/> after a short pause, so a save that writes the file in several steps
/// loads once. A valid file is written to the Theme <see cref="Signal{T}"/> of the app, which restyles the Parts that
/// follow it: the resolved tables are built once for the new Theme, and an Element is redrawn only when a value it shows
/// changed. A file that is invalid keeps the last valid Theme, and its problems are reported by Token name through
/// <see cref="StyleDiagnostics"/>.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var theme = new Signal&lt;Theme&gt;(loader.Load(File.ReadAllText(path)).Theme);
/// using var watcher = ThemeFileWatcher.Watch(path, loader, theme);
///
/// window.Environment = EnvironmentValues.Empty.WithTheme(theme);
/// </code>
/// </example>
public sealed class ThemeFileWatcher : IDisposable
{
    /// <summary>How long after the last change the file is read, in milliseconds.</summary>
    private const int PauseMilliseconds = 100;

    /// <summary>How many times a file that is still locked by the editor is read again.</summary>
    private const int ReadAttempts = 5;

    /// <summary>The full path of the file.</summary>
    private readonly string _path;

    /// <summary>Loads the file.</summary>
    private readonly ThemeLoader _loader;

    /// <summary>The Signal that holds the Theme of the app.</summary>
    private readonly Signal<Theme> _theme;

    /// <summary>Finds the base Theme a file names.</summary>
    private readonly Func<string, Theme?>? _resolveBase;

    /// <summary>Watches the folder of the file.</summary>
    private readonly FileSystemWatcher _watcher;

    /// <summary>Waits for the pause after the last change.</summary>
    private readonly Timer _timer;

    /// <summary>Creates a watcher that is running.</summary>
    /// <param name="path">The file.</param>
    /// <param name="loader">Loads the file.</param>
    /// <param name="theme">The Signal that holds the Theme of the app.</param>
    /// <param name="resolveBase">Finds a base Theme by name.</param>
    private ThemeFileWatcher(string path, ThemeLoader loader, Signal<Theme> theme, Func<string, Theme?>? resolveBase)
    {
        _path = path;
        _loader = loader;
        _theme = theme;
        _resolveBase = resolveBase;
        _timer = new Timer(static state => ((ThemeFileWatcher)state!).Reload(), this, Timeout.Infinite, Timeout.Infinite);
        _watcher = new FileSystemWatcher(Path.GetDirectoryName(path)!, Path.GetFileName(path))
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName | NotifyFilters.CreationTime,
        };
        _watcher.Changed += OnChanged;
        _watcher.Created += OnChanged;
        _watcher.Renamed += OnChanged;
        _watcher.EnableRaisingEvents = true;
    }

    /// <summary>Starts watching a Theme file.</summary>
    /// <param name="path">The file. Its folder must exist.</param>
    /// <param name="loader">Loads the file, with the Tokens and converters of the app.</param>
    /// <param name="theme">The Signal that holds the Theme of the app, which a valid file replaces.</param>
    /// <param name="resolveBase">Finds the Theme that a file names in <c>base</c>. The default is <see langword="null"/>, which knows no name.</param>
    /// <returns>The watcher, or <see langword="null"/> where <see cref="HotReload.IsSupported"/> is <see langword="false"/>, in which case nothing is watched.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="loader"/> or <paramref name="theme"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty.</exception>
    /// <exception cref="DirectoryNotFoundException">The folder of <paramref name="path"/> does not exist.</exception>
    public static ThemeFileWatcher? Watch(string path, ThemeLoader loader, Signal<Theme> theme, Func<string, Theme?>? resolveBase = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        ArgumentNullException.ThrowIfNull(loader);
        ArgumentNullException.ThrowIfNull(theme);

        if (!HotReload.IsSupported)
            return null;

        return new(Path.GetFullPath(path), loader, theme, resolveBase);
    }

    /// <summary>Stops watching the file.</summary>
    public void Dispose()
    {
        _watcher.Dispose();
        _timer.Dispose();
    }

    /// <summary>Restarts the pause when the file changes.</summary>
    /// <param name="sender">The file watcher.</param>
    /// <param name="e">What changed.</param>
    private void OnChanged(object sender, FileSystemEventArgs e)
    {
        try
        {
            _timer.Change(PauseMilliseconds, Timeout.Infinite);
        }
        catch (ObjectDisposedException)
        {
        }
    }

    /// <summary>Loads the file and, when it is valid, gives the app its Theme.</summary>
    private void Reload()
    {
        if (!TryRead(out var json))
        {
            StyleDiagnostics.Report($"The Theme file '{_path}' could not be read, so the last valid Theme stays.");

            return;
        }

        var result = _loader.Load(json, _resolveBase);
        if (!result.IsValid)
        {
            StyleDiagnostics.Report($"The Theme file '{_path}' is invalid, so the last valid Theme stays.");

            return;
        }

        _theme.Value = result.Theme;
    }

    /// <summary>Reads the file, trying again while an editor still holds it.</summary>
    /// <param name="json">The text of the file.</param>
    /// <returns><see langword="true"/> when the file was read.</returns>
    private bool TryRead(out string json)
    {
        for (var attempt = 0; attempt < ReadAttempts; attempt++)
        {
            try
            {
                json = File.ReadAllText(_path);

                return true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Thread.Sleep(PauseMilliseconds / 2);
            }
        }

        json = "";

        return false;
    }
}
