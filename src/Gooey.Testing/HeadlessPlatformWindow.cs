using Gooey.Platform;

namespace Gooey.Testing;

/// <summary>A window of <see cref="HeadlessPlatform"/>, which has no operating system window behind it.</summary>
/// <param name="platform">The platform that created the window.</param>
/// <param name="size">The initial client size, in physical pixels.</param>
/// <param name="events">The receiver of the window's events.</param>
internal sealed class HeadlessPlatformWindow(HeadlessPlatform platform, PixelSize size, IPlatformWindowEvents events) : IPlatformWindow
{
    /// <summary>Whether a frame was requested and has not run yet, as <c>1</c> or <c>0</c>.</summary>
    private int _frameRequested;

    /// <summary>Whether the window has closed.</summary>
    private bool _isClosed;

    /// <inheritdoc/>
    public PixelSize ClientSize { get; private set; } = size;

    /// <inheritdoc/>
    public NativeSurface Surface { get; } = new(NativeSurfaceKind.None, 0);

    /// <inheritdoc/>
    public void Show()
    {
    }

    /// <inheritdoc/>
    public void RequestFrame() => Interlocked.Exchange(ref _frameRequested, 1);

    /// <inheritdoc/>
    public void Resize(PixelSize size)
    {
        ClientSize = size;
        events.OnResized(size);
    }

    /// <inheritdoc/>
    public void Close()
    {
        if (_isClosed)
            return;

        _isClosed = true;
        platform.Remove(this);
        events.OnClosed();
    }

    /// <inheritdoc/>
    public void Dispose() => Close();

    /// <summary>Runs the requested frame, if there is one.</summary>
    public void RunPendingFrame()
    {
        if (Interlocked.Exchange(ref _frameRequested, 0) == 1)
            events.OnFrameRequested();
    }
}
