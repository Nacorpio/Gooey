using Gooey.Input;

namespace Gooey;

public sealed partial class Window
{
    /// <summary>The Elements the mouse pointer is over, from the root to the deepest one.</summary>
    private ElementId[] _hover = new ElementId[16];

    /// <summary>The number of Elements in <see cref="_hover"/>.</summary>
    private int _hoverCount;

    /// <summary>The Elements the mouse pointer is over after the report that is being handled, which swaps with <see cref="_hover"/>.</summary>
    private ElementId[] _nextHover = new ElementId[16];

    /// <summary>The Element that holds the pointer, valid while <see cref="_hasCapture"/> is set.</summary>
    private ElementId _captureOwner;

    /// <summary>Whether an Element holds a pointer.</summary>
    private bool _hasCapture;

    /// <summary>The identifier of the pointer an Element holds.</summary>
    private int _capturePointerId;

    /// <summary>The pointer of the Input Event that is being dispatched.</summary>
    private int _activePointerId;

    /// <summary>The last pointer report, which says where and with what device a held pointer was last seen.</summary>
    private PointerInput _lastPointer;

    /// <summary>The shape of the cursor the platform window shows.</summary>
    private CursorShape _cursor;

    /// <summary>Gets the Element that holds the pointer, or <see langword="null"/> when none does.</summary>
    /// <remarks>An Element takes the pointer with <see cref="InputContext.CapturePointer"/>, and holds it until its press ends or <see cref="CancelPointerCapture"/> is called.</remarks>
    public Element? CapturedElement => _hasCapture && Elements.IsAlive(_captureOwner) ? new Element(this, _captureOwner) : null;

    /// <summary>Takes the pointer away from the Element that holds it, as when the window is deactivated or the system cancels input.</summary>
    /// <remarks>
    /// <para>
    /// The Element gets a <see cref="PointerEventKind.Cancel"/> report, so a Behavior can end a press that will never be
    /// released. A platform calls it when the window loses the active state. It does nothing when no Element holds the pointer.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    public void CancelPointerCapture()
    {
        VerifyUiThread();

        if (!_hasCapture)
            return;

        var owner = _captureOwner;
        _hasCapture = false;
        if (!Elements.IsAlive(owner))
            return;

        var cancel = _lastPointer with { Kind = PointerEventKind.Cancel, Button = PointerButtons.None, Buttons = PointerButtons.None, PointerId = _capturePointerId };
        DispatchTo(new InputEvent(cancel), owner);
    }

    /// <summary>Gives the pointer of the Input Event that is being dispatched to an Element, unless another Element holds it.</summary>
    /// <param name="owner">The Element.</param>
    /// <returns><see langword="true"/> when the Element holds the pointer after the call.</returns>
    internal bool CapturePointer(ElementId owner)
    {
        if (_hasCapture && Elements.IsAlive(_captureOwner))
            return _captureOwner == owner && _capturePointerId == _activePointerId;

        (_hasCapture, _captureOwner, _capturePointerId) = (true, owner, _activePointerId);

        return true;
    }

    /// <summary>Notes the report that is being handled, and finds the Element it must go to because that Element holds its pointer.</summary>
    /// <param name="pointer">The report.</param>
    /// <param name="target">The Element, or <see langword="null"/> when none holds that pointer.</param>
    private void CaptureTargetFor(in PointerInput pointer, out ElementId? target)
    {
        _activePointerId = pointer.PointerId;
        _lastPointer = pointer;
        target = null;
        if (!_hasCapture || pointer.PointerId != _capturePointerId)
            return;

        if (Elements.IsAlive(_captureOwner))
            target = _captureOwner;
        else
            _hasCapture = false;
    }

    /// <summary>Ends the hold on a pointer after the report that ended its press.</summary>
    /// <param name="pointer">The report that was dispatched.</param>
    /// <returns><see langword="true"/> when the hold ended, so the Elements the pointer is over must be found again.</returns>
    private bool EndCaptureAfter(in PointerInput pointer)
    {
        if (!_hasCapture || pointer.PointerId != _capturePointerId || (pointer.Kind != PointerEventKind.Cancel && (pointer.Kind != PointerEventKind.Release || pointer.Buttons != PointerButtons.None)))
            return false;

        _hasCapture = false;

        return true;
    }

    /// <summary>Tells the Elements the mouse pointer entered or left about it, from the deepest Element that left to the deepest that entered.</summary>
    /// <param name="pointer">The report.</param>
    /// <param name="target">The Element the pointer is over, or <see langword="null"/> when it is over none or left the window.</param>
    /// <remarks>Only the mouse hovers: touch and pen reports leave the Elements the pointer is over as they are.</remarks>
    private void TrackHover(in PointerInput pointer, ElementId? target)
    {
        if (pointer.Device != PointerDevice.Mouse)
            return;

        if (Elements.HandlerElementCount == 0)
        {
            _hoverCount = 0;

            return;
        }

        var nextCount = 0;
        if (target is { } over)
            nextCount = Elements.BuildRoute(over, ref _nextHover);
        else if (pointer.Kind is not (PointerEventKind.Leave or PointerEventKind.Cancel))
            nextCount = Elements.BuildRoute(ElementId.Root, ref _nextHover);

        // A held pointer hovers only inside the Element that holds it.
        if (nextCount > 0 && _hasCapture && pointer.PointerId == _capturePointerId && Array.IndexOf(_nextHover, _captureOwner, 0, nextCount) < 0)
            nextCount = 0;

        var common = 0;
        while (common < _hoverCount && common < nextCount && _hover[common] == _nextHover[common])
            common++;

        if (common == _hoverCount && common == nextCount)
            return;

        var previous = _hover;
        var previousCount = _hoverCount;
        (_hover, _nextHover, _hoverCount) = (_nextHover, _hover, nextCount);

        for (var i = previousCount - 1; i >= common; i--)
        {
            if (Elements.HandlersOf(previous[i]) is { } handlers)
                foreach (var behavior in handlers.Behaviors)
                    behavior.OnPointerExit(pointer);
        }

        for (var i = common; i < nextCount; i++)
        {
            if (Elements.HandlersOf(_hover[i]) is { } handlers)
                foreach (var behavior in handlers.Behaviors)
                    behavior.OnPointerEnter(pointer);
        }

        UpdateCursor();
    }

    /// <summary>Shows the cursor of the innermost hovered Element that has one, when it differs from the one shown.</summary>
    /// <remarks>It runs only when the hovered Elements change, so a cursor costs nothing per frame.</remarks>
    private void UpdateCursor()
    {
        var shape = CursorShape.Arrow;
        for (var i = _hoverCount - 1; i >= 0; i--)
        {
            if (Elements.HandlersOf(_hover[i]) is not { } handlers)
                continue;

            var found = false;
            foreach (var behavior in handlers.Behaviors)
            {
                if (behavior is ICursorSource source)
                {
                    (shape, found) = (source.Cursor, true);

                    break;
                }
            }

            if (found)
                break;
        }

        if (shape == _cursor)
            return;

        _cursor = shape;
        _platformWindow.SetCursor(shape);
    }

    /// <summary>Takes the pointer away from the Element that holds it when Escape is pressed, which cancels a drag.</summary>
    /// <param name="input">The Input Event, which may be of any case.</param>
    private void CancelPointerOnEscape(in InputEvent input)
    {
        if (_hasCapture && input.TryGetValue(out KeyInput key) && key is { Kind: KeyEventKind.Down, Key: Key.Escape })
            CancelPointerCapture();
    }

    /// <summary>Sends an Input Event to the Behaviors of one Element only, with no Interceptors and no bubbling.</summary>
    /// <param name="input">The Input Event.</param>
    /// <param name="element">The Element, which may have been removed.</param>
    private void DispatchTo(in InputEvent input, ElementId element)
    {
        if (Elements.HandlersOf(element) is not { } handlers)
            return;

        var context = new InputContext(this, element) { Current = element, Phase = InputPhase.Target };
        foreach (var behavior in handlers.Behaviors)
        {
            behavior.Handle(input, ref context);
            if (!Elements.IsAlive(element))
                break;
        }
    }
}
