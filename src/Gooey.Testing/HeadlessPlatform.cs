using Gooey.Platform;
using Gooey.Platform.Windows;

namespace Gooey.Testing;

/// <summary>A platform with no operating system windows, which runs requested frames only when a test asks.</summary>
/// <remarks>
/// <para>
/// Its windows are never visible and hand GPU backends a <see cref="NativeSurfaceKind.None"/> surface, which a backend
/// renders offscreen. Frames run on the thread that calls <see cref="RunPendingFrames"/> or <see cref="DispatchPending"/>,
/// which must be the thread that created the windows.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var platform = new HeadlessPlatform();
/// using var window = new Window(platform, new RecordingGpuBackend(), new WindowOptions("Test", new PixelSize(320, 200)));
/// platform.RunPendingFrames();
/// window.Flush();
/// </code>
/// </example>
public sealed class HeadlessPlatform : IPlatform
{
    /// <summary>The windows that are open.</summary>
    private readonly List<HeadlessPlatformWindow> _windows = [];

    /// <summary>Gets or sets the fonts Text Elements are found and shaped with. The default is the fonts of Windows, <see cref="WindowsFontSystem.Shared"/>.</summary>
    /// <exception cref="PlatformNotSupportedException">The property is read without a value on an operating system older than Windows 10 22H2.</exception>
    public IFontSystem Fonts
    {
        get => field ?? (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19045)
            ? WindowsFontSystem.Shared
            : throw new PlatformNotSupportedException("The default fonts of a headless platform need Windows 10 22H2 or later."));
        init;
    }

    /// <inheritdoc/>
    public IPlatformWindow CreateWindow(WindowOptions options, IPlatformWindowEvents events)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(events);

        var window = new HeadlessPlatformWindow(this, options.Size, events);
        _windows.Add(window);

        return window;
    }

    /// <inheritdoc/>
    public void Run()
    {
        while (DispatchPending())
            Thread.Yield();
    }

    /// <inheritdoc/>
    public bool DispatchPending()
    {
        RunPendingFrames();

        return _windows.Count > 0;
    }

    /// <inheritdoc/>
    public void Wait(WaitHandle handle)
    {
        ArgumentNullException.ThrowIfNull(handle);

        handle.WaitOne();
    }

    /// <summary>Runs one frame for each window that requested one.</summary>
    public void RunPendingFrames()
    {
        foreach (var window in _windows.ToArray())
            window.RunPendingFrame();
    }

    /// <summary>Forgets a window that has closed.</summary>
    /// <param name="window">The window that closed.</param>
    internal void Remove(HeadlessPlatformWindow window) => _windows.Remove(window);
}
