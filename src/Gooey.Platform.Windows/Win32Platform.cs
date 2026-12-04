using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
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

    /// <summary>The number of windows that are open.</summary>
    private int _openWindows;

    /// <summary>An exception thrown inside the window procedure, rethrown once the message that caused it is dispatched.</summary>
    private ExceptionDispatchInfo? _pendingException;

    /// <summary>Creates a platform on the calling thread, which becomes the UI thread, and registers the window class.</summary>
    public Win32Platform()
    {
        // Fails when the app's manifest has already chosen a DPI awareness, which then wins.
        _ = SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);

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
        _openWindows++;

        return window;
    }

    /// <inheritdoc/>
    public IFontSystem Fonts => WindowsFontSystem.Shared;

    /// <inheritdoc/>
    public void Run()
    {
        while (DispatchPending())
            MsgWaitForMultipleObjectsEx(0, null, INFINITE, QS.QS_ALLINPUT, MWMO.MWMO_INPUTAVAILABLE);
    }

    /// <inheritdoc/>
    public bool DispatchPending()
    {
        MSG message;
        while (PeekMessageW(&message, HWND.NULL, 0, 0, PM.PM_REMOVE))
        {
            TranslateMessage(&message);
            DispatchMessageW(&message);
            RethrowPendingException();
        }

        return _openWindows > 0;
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

    /// <summary>Forgets a window that has been destroyed.</summary>
    internal void OnWindowDestroyed() => _openWindows--;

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
