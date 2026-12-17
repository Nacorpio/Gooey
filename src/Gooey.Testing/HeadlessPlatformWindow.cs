using Gooey.Input;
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

    /// <summary>The timestamp of the platform's time source at which the delayed request is due, or <see langword="null"/> when there is none.</summary>
    private long? _wakeAt;

    /// <inheritdoc/>
    public PixelSize ClientSize { get; private set; } = size;

    /// <inheritdoc/>
    public NativeSurface Surface { get; } = new(NativeSurfaceKind.None, 0);

    /// <inheritdoc/>
    public void Show()
    {
    }

    /// <summary>Gets the time until the delayed request is due, zero when it is due now, or <see langword="null"/> when there is none.</summary>
    public TimeSpan? TimeUntilWake
    {
        get
        {
            if (_wakeAt is not { } wakeAt)
                return null;

            var now = platform.Time.GetTimestamp();

            return now >= wakeAt ? TimeSpan.Zero : platform.Time.GetElapsedTime(now, wakeAt);
        }
    }

    /// <inheritdoc/>
    public void RequestFrame()
    {
        Interlocked.Exchange(ref _frameRequested, 1);
        platform.Wake();
    }

    /// <inheritdoc/>
    public void RequestFrameAfter(TimeSpan delay)
    {
        if (delay == Timeout.InfiniteTimeSpan)
        {
            _wakeAt = null;
            return;
        }

        // The delay is rounded up to the next timestamp, so the frame is never asked for early.
        var timestamps = Math.Ceiling(delay.Ticks * ((double)platform.Time.TimestampFrequency / TimeSpan.TicksPerSecond));
        _wakeAt = platform.Time.GetTimestamp() + (long)timestamps;
    }

    /// <inheritdoc/>
    public void SetCursor(CursorShape shape) => platform.Cursor = shape;

    /// <summary>Gives the window an Input Event, as the platform does on the UI thread.</summary>
    /// <param name="input">The Input Event.</param>
    public void Send(in InputEvent input) => events.OnInput(input);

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
        if (_isClosed)
            return;

        _isClosed = true;
        platform.Remove(this);
        events.OnClosed();
    }

    /// <inheritdoc/>
    public void Dispose() => Close();

    /// <summary>Runs the requested frame, if there is one, or if the delayed request is due.</summary>
    public void RunPendingFrame()
    {
        if (_wakeAt <= platform.Time.GetTimestamp())
        {
            _wakeAt = null;
            RequestFrame();
        }

        if (Interlocked.Exchange(ref _frameRequested, 0) == 1)
            events.OnFrameRequested();
    }
}
