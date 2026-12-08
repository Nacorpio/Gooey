using Gooey;
using Gooey.Platform;
using Gooey.Platform.Windows;

/// <summary>A platform for tests that runs requested frames only when a test asks, on the test's thread.</summary>
public sealed class FakePlatform : IPlatform
{
    /// <summary>The windows that are open.</summary>
    private readonly List<FakePlatformWindow> _windows = [];

    /// <summary>Gets the window created last.</summary>
    public FakePlatformWindow LastWindow => _windows[^1];

    /// <inheritdoc/>
    public IFontSystem Fonts => OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19045)
        ? WindowsFontSystem.Shared
        : throw new PlatformNotSupportedException("The tests need Windows 10 22H2 or later.");

    /// <inheritdoc/>
    public IPictureDecoder PictureDecoder => OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19045)
        ? WindowsPictureDecoder.Shared
        : throw new PlatformNotSupportedException("The tests need Windows 10 22H2 or later.");

    /// <inheritdoc/>
    public IPlatformWindow CreateWindow(WindowOptions options, IPlatformWindowEvents events)
    {
        ArgumentNullException.ThrowIfNull(events);

        var window = new FakePlatformWindow(this, options.Size, events);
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
    internal void Remove(FakePlatformWindow window) => _windows.Remove(window);
}

/// <summary>A window of <see cref="FakePlatform"/>, which has no operating system window behind it.</summary>
/// <param name="platform">The platform that created the window.</param>
/// <param name="size">The initial client size.</param>
/// <param name="events">The receiver of the window's events.</param>
public sealed class FakePlatformWindow(FakePlatform platform, PixelSize size, IPlatformWindowEvents events) : IPlatformWindow
{
    /// <summary>Whether a frame was requested and has not run yet.</summary>
    private int _frameRequested;

    /// <summary>Gets the number of times a frame was requested, including requests that were coalesced.</summary>
    public int FrameRequests { get; private set; }

    /// <summary>Gets whether the window has closed.</summary>
    public bool IsClosed { get; private set; }

    /// <summary>Gets whether the window was shown.</summary>
    public bool IsVisible { get; private set; }

    /// <inheritdoc/>
    public PixelSize ClientSize { get; private set; } = size;

    /// <inheritdoc/>
    public NativeSurface Surface { get; } = new(NativeSurfaceKind.None, 0);

    /// <inheritdoc/>
    public void Show() => IsVisible = true;

    /// <inheritdoc/>
    public void RequestFrame()
    {
        FrameRequests++;
        Interlocked.Exchange(ref _frameRequested, 1);
    }

    /// <summary>Gets the delay of the delayed request made last, or <see cref="Timeout.InfiniteTimeSpan"/> when there is none.</summary>
    public TimeSpan Delay { get; private set; } = Timeout.InfiniteTimeSpan;

    /// <inheritdoc/>
    public void RequestFrameAfter(TimeSpan delay) => Delay = delay;

    /// <summary>Acts as if the time of the delayed request had passed, which asks for a frame.</summary>
    public void ElapseDelay()
    {
        Delay = Timeout.InfiniteTimeSpan;
        RequestFrame();
    }

    /// <summary>Tells the window that it became the active window, or stopped being it, as the platform does on the UI thread.</summary>
    /// <param name="isActive"><see langword="true"/> when the window is the active window now.</param>
    public void SetActive(bool isActive) => events.OnActivationChanged(isActive);

    /// <inheritdoc/>
    public void Resize(PixelSize size)
    {
        ClientSize = size;
        events.OnResized(size);
    }

    /// <inheritdoc/>
    public void Close()
    {
        if (IsClosed)
            return;

        IsClosed = true;
        platform.Remove(this);
        events.OnClosed();
    }

    /// <inheritdoc/>
    public void Dispose() => Close();

    /// <summary>Runs the requested frame, if there is one.</summary>
    internal void RunPendingFrame()
    {
        if (Interlocked.Exchange(ref _frameRequested, 0) == 1)
            events.OnFrameRequested();
    }
}
