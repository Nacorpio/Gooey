using System.Diagnostics;
using System.Runtime.InteropServices;
using Gooey.Commands;
using Gooey.Input;
using TerraFX.Interop.Windows;
using static TerraFX.Interop.Windows.Windows;

namespace Gooey.Platform.Windows;

/// <summary>A Win32 window, created by <see cref="Win32Platform"/>.</summary>
internal sealed unsafe partial class Win32Window : IPlatformWindow
{
    /// <summary>The window style of a normal resizable top-level window.</summary>
    private const uint Style = WS.WS_OVERLAPPEDWINDOW;

    /// <summary>The ID of the window's timer for its delayed request.</summary>
    private const nuint WakeTimerId = 1;

    /// <summary>The low word of the <c>WM_ACTIVATE</c> parameter that says the window was deactivated.</summary>
    private const int WaInactive = 0;

    /// <summary>The receiver of the window's events.</summary>
    private readonly IPlatformWindowEvents _events;

    /// <summary>The handle that lets the window procedure find this object.</summary>
    private GCHandle _self;

    /// <summary>Whether a frame was requested and its message has not been handled yet; set from any thread.</summary>
    private int _frameRequested;

    /// <summary>The shape of the cursor over the client area.</summary>
    private CursorShape _cursor;

    /// <summary>Whether the window is created, so its events may be forwarded.</summary>
    private bool _created;

    /// <summary>Whether the window has been destroyed.</summary>
    private bool _destroyed;

    /// <summary>Creates a hidden window with the given title and client size.</summary>
    /// <param name="platform">The platform that creates the window.</param>
    /// <param name="options">The title and client size.</param>
    /// <param name="events">The receiver of the window's events.</param>
    /// <exception cref="InvalidOperationException">The operating system could not create the window.</exception>
    public Win32Window(Win32Platform platform, WindowOptions options, IPlatformWindowEvents events)
    {
        Platform = platform;
        _events = events;
        _self = GCHandle.Alloc(this);

        fixed (char* className = Win32Platform.WindowClassName)
        fixed (char* title = options.Title)
        {
            Handle = CreateWindowExW(0, className, title, Style, CW_USEDEFAULT, CW_USEDEFAULT, CW_USEDEFAULT, CW_USEDEFAULT,
                HWND.NULL, HMENU.NULL, GetModuleHandleW(null), (void*)GCHandle.ToIntPtr(_self));
        }

        if (Handle == HWND.NULL)
        {
            _self.Free();
            throw new InvalidOperationException($"CreateWindowExW failed with error {Marshal.GetLastSystemError()}.");
        }

        SetClientSize(options.Size);
        _created = true;
    }

    /// <summary>Gets the platform that created the window.</summary>
    public Win32Platform Platform { get; }

    /// <summary>Gets the window handle.</summary>
    public HWND Handle { get; }

    /// <summary>Gets the <see cref="Stopwatch"/> timestamp at which the delayed request is due, or <see cref="long.MaxValue"/> when there is none.</summary>
    public long WakeAt { get; private set; } = long.MaxValue;

    /// <inheritdoc/>
    public PixelSize ClientSize
    {
        get
        {
            RECT rect;
            GetClientRect(Handle, &rect);

            return new PixelSize(rect.right - rect.left, rect.bottom - rect.top);
        }
    }

    /// <inheritdoc/>
    public NativeSurface Surface => new(NativeSurfaceKind.Win32Window, Handle);

    /// <inheritdoc/>
    public void Show() => ShowWindow(Handle, SW.SW_SHOWNORMAL);

    /// <inheritdoc/>
    public void RequestFrame()
    {
        if (Interlocked.Exchange(ref _frameRequested, 1) == 0)
            PostMessageW(Handle, Win32Platform.FrameRequestMessage, 0, 0);
    }

    /// <inheritdoc/>
    public void RequestFrameAfter(TimeSpan delay)
    {
        if (_destroyed)
            return;

        if (delay == Timeout.InfiniteTimeSpan)
        {
            StopWaiting();
            return;
        }

        var counts = Math.Ceiling(delay.Ticks * ((double)Stopwatch.Frequency / TimeSpan.TicksPerSecond));
        WakeAt = Stopwatch.GetTimestamp() + (long)counts;

        // The message loop of the platform waits for WakeAt precisely. A modal loop of Windows, such as the one that runs
        // while the window is dragged or resized, only handles messages, so the window also asks for a timer message.
        var milliseconds = (uint)Math.Clamp(Math.Ceiling(delay.TotalMilliseconds), USER_TIMER_MINIMUM, int.MaxValue);
        if (SetTimer(Handle, WakeTimerId, milliseconds, null) == 0)
            throw new InvalidOperationException($"SetTimer failed with error {Marshal.GetLastSystemError()}.");
    }

    /// <summary>Asks for a frame if the delayed request is due.</summary>
    /// <param name="timestamp">The current <see cref="Stopwatch"/> timestamp.</param>
    public void RequestDueFrame(long timestamp)
    {
        if (timestamp >= WakeAt)
            EndWait();
    }

    /// <inheritdoc/>
    public void SetCursor(CursorShape shape)
    {
        _cursor = shape;
        if (!_destroyed)
            ApplyCursor();
    }

    /// <inheritdoc/>
    public void Resize(PixelSize size)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(size.Width, 1, nameof(size));
        ArgumentOutOfRangeException.ThrowIfLessThan(size.Height, 1, nameof(size));

        SetClientSize(size);
    }

    /// <inheritdoc/>
    public void Close()
    {
        if (!_destroyed)
            DestroyWindow(Handle);
    }

    /// <inheritdoc/>
    public void Dispose() => Close();

    /// <summary>Handles a window message.</summary>
    /// <param name="hwnd">The window handle.</param>
    /// <param name="message">The message.</param>
    /// <param name="wParam">The first message parameter.</param>
    /// <param name="lParam">The second message parameter.</param>
    /// <param name="result">The result of handling the message.</param>
    /// <returns><see langword="true"/> when the window handled the message; <see langword="false"/> when the default handling applies.</returns>
    internal bool TryHandle(HWND hwnd, uint message, WPARAM wParam, LPARAM lParam, out LRESULT result)
    {
        result = 0;
        switch (message)
        {
            case Win32Platform.FrameRequestMessage:
                Interlocked.Exchange(ref _frameRequested, 0);
                if (_created && !_destroyed)
                    _events.OnFrameRequested();
                return true;

            case WM.WM_TIMER when wParam == WakeTimerId:
                EndWait();
                return true;

            case WM.WM_SIZE:
                if (_created && wParam != SIZE_MINIMIZED)
                    _events.OnResized(new PixelSize((int)(lParam & 0xFFFF), (int)((lParam >> 16) & 0xFFFF)));
                return true;

            case WM.WM_POINTERDOWN:
            case WM.WM_POINTERUPDATE:
            case WM.WM_POINTERUP:
            case WM.WM_POINTERLEAVE:
            case WM.WM_POINTERCAPTURECHANGED:
                if (_created && !_destroyed)
                    ForwardPointer(hwnd, message, wParam);

                return true;

            // Windows asks for the cursor each time the mouse moves, so the client area answers with the shape the window set.
            case WM.WM_SETCURSOR when (lParam & 0xFFFF) == HTCLIENT:
                ApplyCursor();
                result = 1;
                return true;

            case WM.WM_MOUSEWHEEL:
            case WM.WM_MOUSEHWHEEL:
                if (_created && !_destroyed)
                    ForwardWheel(hwnd, message, wParam, lParam);

                return true;

            case WM.WM_KEYDOWN:
            case WM.WM_KEYUP:
                if (_created && !_destroyed)
                    ForwardKey(message, wParam, lParam);

                return true;

            // The system keys, which Alt makes, are passed on to the default handling too, so Alt+F4 and the system menu still work.
            case WM.WM_SYSKEYDOWN:
            case WM.WM_SYSKEYUP:
                if (_created && !_destroyed)
                    ForwardKey(message, wParam, lParam);

                return false;

            case WM.WM_CHAR:
                if (_created && !_destroyed)
                    ForwardCharacter(wParam);

                return true;

            // Both messages report activation, and the default handling still runs, so the title bar changes with the state.
            case WM.WM_ACTIVATE:
                if (_created && !_destroyed)
                    _events.OnActivationChanged((int)(wParam & 0xFFFF) != WaInactive);

                return false;

            case WM.WM_NCACTIVATE:
                if (_created && !_destroyed)
                    _events.OnActivationChanged(wParam != 0);

                return false;

            // The frames the render thread presents cover the client area, so erasing it first would only flicker.
            case WM.WM_ERASEBKGND:
                result = 1;
                return true;

            case WM.WM_DPICHANGED:
                var suggested = (RECT*)lParam;
                SetWindowPos(hwnd, HWND.NULL, suggested->left, suggested->top, suggested->right - suggested->left,
                    suggested->bottom - suggested->top, SWP.SWP_NOZORDER | SWP.SWP_NOACTIVATE);
                return true;

            case WM.WM_DESTROY:
                _destroyed = true;
                StopWaiting();
                Platform.OnWindowDestroyed(this);
                _events.OnClosed();
                return true;

            case WM.WM_NCDESTROY:
                SetWindowLongPtrW(hwnd, GWLP.GWLP_USERDATA, 0);
                _self.Free();
                return false;

            default:
                return false;
        }
    }

    /// <summary>Makes Windows show the cursor of <see cref="_cursor"/>.</summary>
    private void ApplyCursor()
    {
        var name = _cursor switch
        {
            CursorShape.Hand => IDC.IDC_HAND,
            CursorShape.Text => IDC.IDC_IBEAM,
            CursorShape.ResizeHorizontal => IDC.IDC_SIZEWE,
            CursorShape.ResizeVertical => IDC.IDC_SIZENS,
            CursorShape.ResizeNorthWestSouthEast => IDC.IDC_SIZENWSE,
            CursorShape.ResizeNorthEastSouthWest => IDC.IDC_SIZENESW,
            CursorShape.Move => IDC.IDC_SIZEALL,
            CursorShape.NotAllowed => IDC.IDC_NO,
            _ => IDC.IDC_ARROW,
        };

        _ = TerraFX.Interop.Windows.Windows.SetCursor(LoadCursorW(HINSTANCE.NULL, name));
    }

    /// <summary>Converts a pointer message to an Input Event and passes it on.</summary>
    /// <param name="hwnd">The window handle.</param>
    /// <param name="message">The pointer message.</param>
    /// <param name="wParam">The first message parameter, which holds the pointer ID.</param>
    private void ForwardPointer(HWND hwnd, uint message, WPARAM wParam)
    {
        var id = (uint)(wParam & 0xFFFF);
        POINTER_INFO info;
        if (!GetPointerInfo(id, &info))
            return;

        var position = info.ptPixelLocation;
        ScreenToClient(hwnd, &position);

        var device = info.pointerType switch
        {
            (uint)POINTER_INPUT_TYPE.PT_TOUCH => PointerDevice.Touch,
            (uint)POINTER_INPUT_TYPE.PT_PEN => PointerDevice.Pen,
            _ => PointerDevice.Mouse,
        };

        var buttons = PointerButtons.None;
        if ((info.pointerFlags & POINTER.POINTER_FLAG_FIRSTBUTTON) != 0)
            buttons |= PointerButtons.Primary;
        if ((info.pointerFlags & POINTER.POINTER_FLAG_SECONDBUTTON) != 0)
            buttons |= PointerButtons.Secondary;
        if ((info.pointerFlags & POINTER.POINTER_FLAG_THIRDBUTTON) != 0)
            buttons |= PointerButtons.Middle;
        if ((info.pointerFlags & POINTER.POINTER_FLAG_FOURTHBUTTON) != 0)
            buttons |= PointerButtons.Back;
        if ((info.pointerFlags & POINTER.POINTER_FLAG_FIFTHBUTTON) != 0)
            buttons |= PointerButtons.Forward;

        var kind = PointerEventKind.Move;
        var changed = PointerButtons.None;
        switch (info.ButtonChangeType)
        {
            case POINTER_BUTTON_CHANGE_TYPE.POINTER_CHANGE_FIRSTBUTTON_DOWN: (kind, changed) = (PointerEventKind.Press, PointerButtons.Primary); break;
            case POINTER_BUTTON_CHANGE_TYPE.POINTER_CHANGE_FIRSTBUTTON_UP: (kind, changed) = (PointerEventKind.Release, PointerButtons.Primary); break;
            case POINTER_BUTTON_CHANGE_TYPE.POINTER_CHANGE_SECONDBUTTON_DOWN: (kind, changed) = (PointerEventKind.Press, PointerButtons.Secondary); break;
            case POINTER_BUTTON_CHANGE_TYPE.POINTER_CHANGE_SECONDBUTTON_UP: (kind, changed) = (PointerEventKind.Release, PointerButtons.Secondary); break;
            case POINTER_BUTTON_CHANGE_TYPE.POINTER_CHANGE_THIRDBUTTON_DOWN: (kind, changed) = (PointerEventKind.Press, PointerButtons.Middle); break;
            case POINTER_BUTTON_CHANGE_TYPE.POINTER_CHANGE_THIRDBUTTON_UP: (kind, changed) = (PointerEventKind.Release, PointerButtons.Middle); break;
            case POINTER_BUTTON_CHANGE_TYPE.POINTER_CHANGE_FOURTHBUTTON_DOWN: (kind, changed) = (PointerEventKind.Press, PointerButtons.Back); break;
            case POINTER_BUTTON_CHANGE_TYPE.POINTER_CHANGE_FOURTHBUTTON_UP: (kind, changed) = (PointerEventKind.Release, PointerButtons.Back); break;
            case POINTER_BUTTON_CHANGE_TYPE.POINTER_CHANGE_FIFTHBUTTON_DOWN: (kind, changed) = (PointerEventKind.Press, PointerButtons.Forward); break;
            case POINTER_BUTTON_CHANGE_TYPE.POINTER_CHANGE_FIFTHBUTTON_UP: (kind, changed) = (PointerEventKind.Release, PointerButtons.Forward); break;
        }

        // A touch or a pen reports its contact as the first button, with no change type on some drivers, so the message decides.
        if (kind == PointerEventKind.Move && message == WM.WM_POINTERDOWN)
            (kind, changed) = (PointerEventKind.Press, PointerButtons.Primary);
        else if (kind == PointerEventKind.Move && message == WM.WM_POINTERUP)
            (kind, changed) = (PointerEventKind.Release, PointerButtons.Primary);

        if (message == WM.WM_POINTERLEAVE)
            kind = PointerEventKind.Leave;
        else if (message == WM.WM_POINTERCAPTURECHANGED)
            kind = PointerEventKind.Cancel;

        var modifiers = KeyModifiers.None;
        if (GetKeyState(VK.VK_CONTROL) < 0)
            modifiers |= KeyModifiers.Ctrl;
        if (GetKeyState(VK.VK_MENU) < 0)
            modifiers |= KeyModifiers.Alt;
        if (GetKeyState(VK.VK_SHIFT) < 0)
            modifiers |= KeyModifiers.Shift;
        if (GetKeyState(VK.VK_LWIN) < 0 || GetKeyState(VK.VK_RWIN) < 0)
            modifiers |= KeyModifiers.Meta;

        _events.OnInput(new InputEvent(new PointerInput(kind, new Point(position.x, position.y), device, (int)id, changed, buttons, modifiers, Stopwatch.GetTimestamp())));
    }

    /// <summary>Converts a wheel message to an Input Event and passes it on.</summary>
    /// <param name="hwnd">The window handle.</param>
    /// <param name="message">The wheel message, vertical or horizontal.</param>
    /// <param name="wParam">The first message parameter: the modifier flags in the low word, and the distance in the high word, in multiples of <c>WHEEL_DELTA</c>.</param>
    /// <param name="lParam">The second message parameter, which holds the pointer position on the screen.</param>
    private void ForwardWheel(HWND hwnd, uint message, WPARAM wParam, LPARAM lParam)
    {
        var notches = (short)((wParam >> 16) & 0xFFFF) / 120f;
        var position = new POINT { x = (short)(lParam & 0xFFFF), y = (short)((lParam >> 16) & 0xFFFF) };
        ScreenToClient(hwnd, &position);

        // The system setting counts lines per notch; a line is about 16 device-independent pixels of a standard text size.
        uint lines = 3;
        SystemParametersInfoW(SPI.SPI_GETWHEELSCROLLLINES, 0, &lines, 0);
        var pixelsPerNotch = lines * 16f * GetDpiForWindow(hwnd) / 96f;

        // Windows reports a turn away from the user, which scrolls up, as positive.
        var deltaX = 0f;
        var deltaY = 0f;
        if (message == WM.WM_MOUSEHWHEEL)
            deltaX = notches * pixelsPerNotch;
        else
            deltaY = -notches * pixelsPerNotch;

        var modifiers = KeyModifiers.None;
        if (GetKeyState(VK.VK_CONTROL) < 0)
            modifiers |= KeyModifiers.Ctrl;
        if (GetKeyState(VK.VK_MENU) < 0)
            modifiers |= KeyModifiers.Alt;
        if (GetKeyState(VK.VK_SHIFT) < 0)
            modifiers |= KeyModifiers.Shift;
        if (GetKeyState(VK.VK_LWIN) < 0 || GetKeyState(VK.VK_RWIN) < 0)
            modifiers |= KeyModifiers.Meta;

        _events.OnInput(new InputEvent(new WheelInput(new Point(position.x, position.y), deltaX, deltaY, PointerDevice.Mouse, false, modifiers, Stopwatch.GetTimestamp())));
    }

    /// <summary>Ends the wait for the delayed request and asks for its frame.</summary>
    private void EndWait()
    {
        StopWaiting();
        RequestFrame();
    }

    /// <summary>Forgets the delayed request and stops its timer.</summary>
    private void StopWaiting()
    {
        if (WakeAt == long.MaxValue)
            return;

        WakeAt = long.MaxValue;
        KillTimer(Handle, WakeTimerId);
    }

    /// <summary>Sizes the window so its client area has the given size at the window's current DPI.</summary>
    /// <param name="size">The client size, in physical pixels.</param>
    private void SetClientSize(PixelSize size)
    {
        var rect = new RECT(0, 0, size.Width, size.Height);
        AdjustWindowRectExForDpi(&rect, Style, false, 0, GetDpiForWindow(Handle));
        SetWindowPos(Handle, HWND.NULL, 0, 0, rect.right - rect.left, rect.bottom - rect.top,
            SWP.SWP_NOMOVE | SWP.SWP_NOZORDER | SWP.SWP_NOACTIVATE);
    }
}
