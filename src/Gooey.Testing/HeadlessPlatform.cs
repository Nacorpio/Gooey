using System.Diagnostics;
using Gooey.Commands;
using Gooey.Input;
using Gooey.Platform;
using Gooey.Platform.Windows;

namespace Gooey.Testing;

/// <summary>A platform with no operating system windows, which runs frames when a test asks, or while it <see cref="Run"/>s.</summary>
/// <remarks>
/// <para>
/// Its windows are never visible and hand GPU backends a <see cref="NativeSurfaceKind.None"/> surface, which a backend
/// renders offscreen. Frames run on the thread that calls <see cref="RunPendingFrames"/> or <see cref="DispatchPending"/>,
/// which must be the thread that created the windows.
/// </para>
/// <para>
/// A delayed request of a window, such as for a wake-up of its Animation Clock, is due by the platform's
/// <see cref="Time"/>. Calling <see cref="RunPendingFrames"/> runs the frames that are due and never waits.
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
public sealed partial class HeadlessPlatform : IPlatform
{
    /// <summary>Signaled when a window requests a frame, which may happen on any thread.</summary>
    private readonly AutoResetEvent _requested = new(false);

    /// <summary>The windows that are open. The array is replaced when a window opens or closes, so frames can run while it does.</summary>
    private HeadlessPlatformWindow[] _windows = [];

    /// <summary>The buttons <see cref="SendPointer"/> has pressed and not released.</summary>
    private PointerButtons _buttons;

    /// <summary>Gets or sets the fonts Text Elements are found and shaped with. The default is the fonts of Windows, <see cref="WindowsFontSystem.Shared"/>.</summary>
    /// <exception cref="PlatformNotSupportedException">The property is read without a value on an operating system older than Windows 10 22H2.</exception>
    public IFontSystem Fonts
    {
        get => field ?? (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19045)
            ? WindowsFontSystem.Shared
            : throw new PlatformNotSupportedException("The default fonts of a headless platform need Windows 10 22H2 or later."));
        init;
    }

    /// <summary>Gets or sets the decoder of encoded picture files. The default is that of Windows, <see cref="WindowsPictureDecoder.Shared"/>.</summary>
    /// <exception cref="PlatformNotSupportedException">The property is read without a value on an operating system older than Windows 10 22H2.</exception>
    public IPictureDecoder PictureDecoder
    {
        get => field ?? (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19045)
            ? WindowsPictureDecoder.Shared
            : throw new PlatformNotSupportedException("The default picture decoder of a headless platform needs Windows 10 22H2 or later."));
        init;
    }

    /// <inheritdoc/>
    public TimeProvider Time { get; init; } = TimeProvider.System;

    /// <summary>Gets or sets the thresholds of gestures. The default is <see cref="GestureSettings.Default"/>.</summary>
    public IGestureSettings Gestures { get; init; } = GestureSettings.Default;

    /// <summary>Gets the shape of the cursor the windows set last, which is <see cref="CursorShape.Arrow"/> until one sets another.</summary>
    public CursorShape Cursor { get; internal set; }

    /// <summary>Gets the time until the earliest delayed request of a window is due, zero when one is due now, or <see langword="null"/> when no window waits for one.</summary>
    public TimeSpan? TimeUntilNextWake
    {
        get
        {
            TimeSpan? earliest = null;
            foreach (var window in _windows)
            {
                if (window.TimeUntilWake is { } time && (earliest is null || time < earliest))
                    earliest = time;
            }

            return earliest;
        }
    }

    /// <inheritdoc/>
    public IPlatformWindow CreateWindow(WindowOptions options, IPlatformWindowEvents events)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(events);

        var window = new HeadlessPlatformWindow(this, options.Size, events);
        _windows = [.. _windows, window];

        return window;
    }

    /// <inheritdoc/>
    /// <remarks>
    /// <para>
    /// Between frames the thread sleeps until a window requests one or the earliest delayed request is due. With a
    /// <see cref="ManualTimeProvider"/>, advancing the time does not end the sleep, so call
    /// <see cref="RunPendingFrames"/> instead.
    /// </para>
    /// </remarks>
    public void Run()
    {
        while (DispatchPending())
            Sleep();
    }

    /// <inheritdoc/>
    public bool DispatchPending()
    {
        RunPendingFrames();

        return _windows.Length > 0;
    }

    /// <inheritdoc/>
    public void Wait(WaitHandle handle)
    {
        ArgumentNullException.ThrowIfNull(handle);

        handle.WaitOne();
    }

    /// <summary>Gives every window an Input Event, as an operating system would on the UI thread.</summary>
    /// <param name="input">The Input Event.</param>
    public void SendInput(in InputEvent input)
    {
        foreach (var window in _windows)
            window.Send(input);
    }

    /// <summary>Gives every window a pointer Input Event, and keeps which buttons are down.</summary>
    /// <param name="kind">What the pointer did.</param>
    /// <param name="position">Where the pointer is, in physical pixels from the top-left corner of the client area.</param>
    /// <param name="button">The button that changed, for <see cref="PointerEventKind.Press"/> and <see cref="PointerEventKind.Release"/>. The default is <see cref="PointerButtons.Primary"/>.</param>
    /// <param name="device">The kind of device. The default is <see cref="PointerDevice.Mouse"/>.</param>
    /// <param name="modifiers">The modifier keys that are down. The default is <see cref="KeyModifiers.None"/>.</param>
    /// <param name="pointerId">The identifier of the pointer, such as a finger. The default is <c>0</c>.</param>
    public void SendPointer(PointerEventKind kind, Point position, PointerButtons button = PointerButtons.Primary, PointerDevice device = PointerDevice.Mouse, KeyModifiers modifiers = KeyModifiers.None, int pointerId = 0)
    {
        var changed = kind is PointerEventKind.Press or PointerEventKind.Release ? button : PointerButtons.None;
        if (kind == PointerEventKind.Press)
            _buttons |= button;
        else if (kind == PointerEventKind.Release)
            _buttons &= ~button;
        else if (kind is PointerEventKind.Leave or PointerEventKind.Cancel)
            _buttons = PointerButtons.None;

        SendInput(new InputEvent(new PointerInput(kind, position, device, pointerId, changed, _buttons, modifiers, Stopwatch.GetTimestamp())));
    }

    /// <summary>Gives every window a wheel Input Event.</summary>
    /// <param name="position">Where the pointer is, in physical pixels from the top-left corner of the client area.</param>
    /// <param name="deltaX">How far to scroll along the flow, in physical pixels: positive toward the end of the flow.</param>
    /// <param name="deltaY">How far to scroll down, in physical pixels: positive toward the bottom of the content.</param>
    /// <param name="modifiers">The modifier keys that are down. The default is <see cref="KeyModifiers.None"/>.</param>
    /// <param name="device">The kind of device: <see cref="PointerDevice.Touch"/> sends a touch pan. The default is <see cref="PointerDevice.Mouse"/>.</param>
    /// <param name="isPrecise"><see langword="true"/> to send exact pixels, as a trackpad does. The default is <see langword="false"/>.</param>
    public void SendWheel(Point position, float deltaX, float deltaY, KeyModifiers modifiers = KeyModifiers.None, PointerDevice device = PointerDevice.Mouse, bool isPrecise = false) =>
        SendInput(new InputEvent(new WheelInput(position, deltaX, deltaY, device, isPrecise, modifiers, Stopwatch.GetTimestamp())));

    /// <summary>Tells every window that it became the active window, or stopped being it, as an operating system would on the UI thread.</summary>
    /// <param name="isActive"><see langword="true"/> when the windows are active now.</param>
    public void SetActive(bool isActive)
    {
        foreach (var window in _windows)
            window.SetActive(isActive);
    }

    /// <summary>Runs one frame for each window that requested one, or whose delayed request is due.</summary>
    public void RunPendingFrames()
    {
        foreach (var window in _windows)
            window.RunPendingFrame();
    }

    /// <summary>Forgets a window that has closed.</summary>
    /// <param name="window">The window that closed.</param>
    internal void Remove(HeadlessPlatformWindow window) => _windows = [.. _windows.Where(other => other != window)];

    /// <summary>Ends the sleep of <see cref="Run"/>. It may be called from any thread.</summary>
    internal void Wake() => _requested.Set();

    /// <summary>Blocks until a window requests a frame or the earliest delayed request is due.</summary>
    private void Sleep()
    {
        var milliseconds = Timeout.Infinite;
        if (TimeUntilNextWake is { } time)
            milliseconds = (int)Math.Min(Math.Ceiling(time.TotalMilliseconds), int.MaxValue);

        _requested.WaitOne(milliseconds);
    }
}
