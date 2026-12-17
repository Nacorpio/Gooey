using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Gooey.Input;
using TerraFX.Interop.Windows;
using static TerraFX.Interop.Windows.Windows;

[assembly: SupportedOSPlatform("windows10.0.19045")]

namespace Gooey.Platform.Windows;

/// <summary>The Windows platform: Win32 windows and the message loop of the UI thread.</summary>
/// <remarks>
/// <para>
/// The thread that creates the platform is the UI thread; windows must be created and the message loop run on it.
/// The process is made per-monitor DPI aware, so window sizes are in physical pixels.
/// </para>
/// <para>
/// <see cref="Run"/> sleeps until a message or input arrives, or until the earliest delayed request of a window is due,
/// such as for a wake-up of its Animation Clock, which it waits for with a high-resolution timer. An app that runs a
/// message loop of its own receives those requests as timer messages, with the precision of Windows timers.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var platform = new Win32Platform();
/// using var window = new Window(platform, new Direct3D12Backend(), new WindowOptions("Hello", new PixelSize(800, 600)));
/// platform.Run();
/// </code>
/// </example>
public sealed unsafe class Win32Platform : IPlatform
{
    /// <summary>The name of the window class every Gooey window uses.</summary>
    internal const string WindowClassName = "GooeyWindow";

    /// <summary>The message a window posts to itself to run a requested frame.</summary>
    internal const uint FrameRequestMessage = WM.WM_APP + 1;

    /// <summary>The windows that are open. The array is replaced when a window opens or closes.</summary>
    private Win32Window[] _windows = [];

    /// <summary>The timer <see cref="Run"/> sleeps on until a delayed request is due, or a null handle while none was needed.</summary>
    private HANDLE _wakeTimer;

    /// <summary>An exception thrown inside the window procedure, rethrown once the message that caused it is dispatched.</summary>
    private ExceptionDispatchInfo? _pendingException;

    /// <summary>Creates a platform on the calling thread, which becomes the UI thread, and registers the window class.</summary>
    public Win32Platform()
    {
        // Fails when the app's manifest has already chosen a DPI awareness, which then wins.
        _ = SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);

        // Without this the mouse sends WM_MOUSE messages, and mouse, touch and pen would take two paths.
        _ = EnableMouseInPointer(true);

        fixed (char* className = WindowClassName)
        {
            var windowClass = new WNDCLASSEXW
            {
                cbSize = (uint)sizeof(WNDCLASSEXW),
                style = CS.CS_HREDRAW | CS.CS_VREDRAW,
                lpfnWndProc = &WindowProcedure,
                hInstance = GetModuleHandleW(null),
                hCursor = LoadCursorW(HINSTANCE.NULL, IDC.IDC_ARROW),
                lpszClassName = className,
            };

            if (RegisterClassExW(&windowClass) == 0 && Marshal.GetLastSystemError() != TerraFX.Interop.Windows.ERROR.ERROR_CLASS_ALREADY_EXISTS)
                throw new InvalidOperationException($"RegisterClassExW failed with error {Marshal.GetLastSystemError()}.");
        }
    }

    /// <inheritdoc/>
    public IPlatformWindow CreateWindow(WindowOptions options, IPlatformWindowEvents events)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(events);

        var window = new Win32Window(this, options, events);
        _windows = [.. _windows, window];

        return window;
    }

    /// <inheritdoc/>
    public IFontSystem Fonts => WindowsFontSystem.Shared;

    /// <inheritdoc/>
    public IPictureDecoder PictureDecoder => WindowsPictureDecoder.Shared;

    /// <inheritdoc/>
    public IGestureSettings Gestures { get; } = new Win32GestureSettings();

    /// <inheritdoc/>
    public void Run()
    {
        while (DispatchPending())
            Sleep();
    }

    /// <inheritdoc/>
    public bool DispatchPending()
    {
        // Asked once per call, so a window that is always due cannot keep the messages and input behind it waiting.
        RequestDueFrames();

        MSG message;
        while (PeekMessageW(&message, HWND.NULL, 0, 0, PM.PM_REMOVE))
        {
            TranslateMessage(&message);
            DispatchMessageW(&message);
            RethrowPendingException();
        }

        return _windows.Length > 0;
    }

    /// <inheritdoc/>
    public void Wait(WaitHandle handle)
    {
        ArgumentNullException.ThrowIfNull(handle);

        var native = (HANDLE)handle.SafeWaitHandle.DangerousGetHandle();
        while (true)
        {
            var result = MsgWaitForMultipleObjectsEx(1, &native, INFINITE, QS.QS_SENDMESSAGE, 0);
            if (result == WAIT.WAIT_OBJECT_0)
                return;

            if (result == WAIT.WAIT_FAILED)
                throw new InvalidOperationException($"MsgWaitForMultipleObjectsEx failed with error {Marshal.GetLastSystemError()}.");

            // Peeking with only sent messages in the filter dispatches them and leaves posted messages and input queued.
            MSG message;
            PeekMessageW(&message, HWND.NULL, 0, 0, PM.PM_NOREMOVE | PM.PM_QS_SENDMESSAGE);
        }
    }

    /// <summary>Forgets a window that has been destroyed, and releases the timer with the last one.</summary>
    /// <param name="window">The window that was destroyed.</param>
    internal void OnWindowDestroyed(Win32Window window)
    {
        _windows = [.. _windows.Where(other => other != window)];
        if (_windows.Length > 0 || _wakeTimer == HANDLE.NULL)
            return;

        CloseHandle(_wakeTimer);
        _wakeTimer = HANDLE.NULL;
    }

    /// <summary>Asks for the frame of each window whose delayed request is due.</summary>
    private void RequestDueFrames()
    {
        if (_windows.Length == 0)
            return;

        var now = Stopwatch.GetTimestamp();
        foreach (var window in _windows)
            window.RequestDueFrame(now);
    }

    /// <summary>Blocks until a message or input arrives, or the earliest delayed request of a window is due.</summary>
    private void Sleep()
    {
        var earliest = long.MaxValue;
        foreach (var window in _windows)
            earliest = Math.Min(earliest, window.WakeAt);

        if (earliest == long.MaxValue)
        {
            MsgWaitForMultipleObjectsEx(0, null, INFINITE, QS.QS_ALLINPUT, MWMO.MWMO_INPUTAVAILABLE);
            return;
        }

        var timer = SetWakeTimer(Stopwatch.GetElapsedTime(Stopwatch.GetTimestamp(), earliest));
        MsgWaitForMultipleObjectsEx(1, &timer, INFINITE, QS.QS_ALLINPUT, MWMO.MWMO_INPUTAVAILABLE);
    }

    /// <summary>Sets the timer of the message loop, creating it the first time.</summary>
    /// <param name="delay">The time until it is signaled; it is signaled at once when this is not positive.</param>
    /// <returns>The handle of the timer.</returns>
    /// <exception cref="InvalidOperationException">The operating system could not create or set the timer.</exception>
    private HANDLE SetWakeTimer(TimeSpan delay)
    {
        if (_wakeTimer == HANDLE.NULL)
        {
            _wakeTimer = CreateWaitableTimerExW(null, null, CREATE.CREATE_WAITABLE_TIMER_HIGH_RESOLUTION, TIMER_ALL_ACCESS);
            if (_wakeTimer == HANDLE.NULL)
                throw new InvalidOperationException($"CreateWaitableTimerExW failed with error {Marshal.GetLastSystemError()}.");
        }

        // A negative due time counts from now, in units of 100 nanoseconds, which are the ticks of a TimeSpan.
        LARGE_INTEGER due;
        due.QuadPart = -Math.Max(delay.Ticks, 1);
        if (!SetWaitableTimer(_wakeTimer, &due, 0, null, null, false))
            throw new InvalidOperationException($"SetWaitableTimer failed with error {Marshal.GetLastSystemError()}.");

        return _wakeTimer;
    }

    /// <summary>Rethrows an exception the window procedure caught, on the UI thread outside native code.</summary>
    private void RethrowPendingException()
    {
        var exception = _pendingException;
        _pendingException = null;
        exception?.Throw();
    }

    /// <summary>Routes a window message to the <see cref="Win32Window"/> it belongs to.</summary>
    /// <param name="hwnd">The window handle.</param>
    /// <param name="message">The message.</param>
    /// <param name="wParam">The first message parameter.</param>
    /// <param name="lParam">The second message parameter.</param>
    /// <returns>The result of handling the message.</returns>
    [UnmanagedCallersOnly]
    private static LRESULT WindowProcedure(HWND hwnd, uint message, WPARAM wParam, LPARAM lParam)
    {
        if (message == WM.WM_NCCREATE)
        {
            var create = (CREATESTRUCTW*)lParam;
            SetWindowLongPtrW(hwnd, GWLP.GWLP_USERDATA, (nint)create->lpCreateParams);
        }

        var handle = GetWindowLongPtrW(hwnd, GWLP.GWLP_USERDATA);
        if (handle == 0)
            return DefWindowProcW(hwnd, message, wParam, lParam);

        var window = (Win32Window)GCHandle.FromIntPtr(handle).Target!;

        // An exception must not unwind through native frames, so it is kept and rethrown by the message loop.
        try
        {
            if (window.TryHandle(hwnd, message, wParam, lParam, out var result))
                return result;
        }
        catch (Exception exception)
        {
            window.Platform._pendingException ??= ExceptionDispatchInfo.Capture(exception);

            return 0;
        }

        return DefWindowProcW(hwnd, message, wParam, lParam);
    }
}
