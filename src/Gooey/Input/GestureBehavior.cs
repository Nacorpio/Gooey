using Gooey.Commands;

namespace Gooey.Input;

/// <summary>A <see cref="Behavior"/> that recognizes clicks, double clicks, long presses and drags from the pointer reports of its Element, so no Behavior has to do its own thresholds and timing.</summary>
/// <remarks>
/// <para>
/// A press of the primary button starts a gesture. If the pointer is released with no more movement than
/// <see cref="IGestureSettings.DragThreshold"/>, it is a <see cref="Clicked"/>. A second click within
/// <see cref="IGestureSettings.DoubleClickTime"/> and <see cref="IGestureSettings.DoubleClickDistance"/> of the first press
/// is also a <see cref="DoubleClicked"/>, and the click after it starts a new series. If the pointer moves farther first, a
/// drag starts: <see cref="DragStarted"/>, <see cref="DragMoved"/> for each move, then <see cref="DragEnded"/> on release or
/// <see cref="DragCanceled"/> when Escape is pressed, the window is deactivated or the pointer is lost. A drag carries no data yet.
/// </para>
/// <para>
/// The secondary button makes a <see cref="SecondaryClicked"/> on release. Touch and pen follow the same gestures, and a
/// press that stays still for <see cref="IGestureSettings.LongPressTime"/> is a <see cref="SecondaryClicked"/> too, which
/// fires when the time is up and not on release. A long press is timed with a Wake-up of the window's Animation Clock, so
/// nothing runs per frame.
/// </para>
/// <para>
/// The thresholds come from <see cref="Settings"/>, or when that is <see langword="null"/>, from the
/// <see cref="IGestureSettings"/> in the Environment of the Element, which the platform provides. Time comes from the
/// <see cref="TimeProvider"/> in the Environment, which a test replaces with a <c>ManualTimeProvider</c>. The Behavior takes
/// the pointer with <see cref="InputContext.CapturePointer"/> and follows one pointer at a time. When a descendant already holds the pointer,
/// the Behavior still sees the reports that bubble up, including a <see cref="PointerEventKind.Cancel"/>, which bubbles from the holder.
/// It lets every event continue to the ancestors, and allocates nothing while it recognizes a gesture.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var gestures = box.AddBehavior(new GestureBehavior());
/// gestures.Clicked += (in GestureInput gesture) => Open();
/// gestures.DoubleClicked += (in GestureInput gesture) => Rename();
/// gestures.DragMoved += (in GestureInput gesture) => offset += gesture.Delta.X;
/// </code>
/// </example>
public sealed class GestureBehavior : Behavior
{
    /// <summary>Where a gesture is.</summary>
    private enum Phase : byte
    {
        /// <summary>No press is being followed.</summary>
        Idle,

        /// <summary>A press is down and has not moved past the drag threshold.</summary>
        Pending,

        /// <summary>The press became a drag.</summary>
        Dragging,

        /// <summary>The press can no longer be a click, and is not a drag, as after a long press or a move of the secondary button.</summary>
        Spent,
    }

    /// <summary>The phase of the press that is being followed.</summary>
    private Phase _phase;

    /// <summary>The pointer of the press that is being followed.</summary>
    private int _pointerId;

    /// <summary>The device of the press that is being followed.</summary>
    private PointerDevice _device;

    /// <summary>The button of the press that is being followed.</summary>
    private PointerButtons _button;

    /// <summary>The modifier keys down at the press that is being followed.</summary>
    private KeyModifiers _modifiers;

    /// <summary>Where the press that is being followed began.</summary>
    private Point _origin;

    /// <summary>Where the pointer was at the last report of the press that is being followed.</summary>
    private Point _last;

    /// <summary>The thresholds of the press that is being followed.</summary>
    private IGestureSettings? _active;

    /// <summary>The time source of the press that is being followed.</summary>
    private TimeProvider? _time;

    /// <summary>The time source timestamp of the press that is being followed.</summary>
    private long _pressTimestamp;

    /// <summary>Whether a click that a second click can join is remembered.</summary>
    private bool _hasClick;

    /// <summary>The timestamp of the press of the remembered click.</summary>
    private long _clickTimestamp;

    /// <summary>The position of the press of the remembered click.</summary>
    private Point _clickOrigin;

    /// <summary>The device of the remembered click.</summary>
    private PointerDevice _clickDevice;

    /// <summary>The Wake-up that ends a long press, created at the first press of touch or pen.</summary>
    private WakeUp? _longPress;

    /// <summary>Creates a Behavior with no handlers that reads its thresholds from the Environment.</summary>
    public GestureBehavior()
    {
    }

    /// <summary>Gets or sets the thresholds and times to use in place of the ones in the Environment. The default is <see langword="null"/>, which uses the Environment's.</summary>
    public IGestureSettings? Settings { get; set; }

    /// <summary>Gets whether a press is being followed, as a click that can still happen or as a drag.</summary>
    public bool IsActive => _phase != Phase.Idle;

    /// <summary>Gets whether a drag is in progress.</summary>
    public bool IsDragging => _phase == Phase.Dragging;

    /// <summary>Occurs when the primary button was pressed and released without moving past the drag threshold.</summary>
    public event GestureHandler? Clicked;

    /// <summary>Occurs, after <see cref="Clicked"/>, when the click was the second of a double click.</summary>
    public event GestureHandler? DoubleClicked;

    /// <summary>Occurs when the secondary button was clicked, or touch or pen was held still for the long press time.</summary>
    public event GestureHandler? SecondaryClicked;

    /// <summary>Occurs when a pressed pointer moved past the drag threshold.</summary>
    public event GestureHandler? DragStarted;

    /// <summary>Occurs for each move of the pointer after a drag started.</summary>
    public event GestureHandler? DragMoved;

    /// <summary>Occurs when a dragged pointer was released.</summary>
    public event GestureHandler? DragEnded;

    /// <summary>Occurs when a drag was taken away, by Escape or because the pointer was lost.</summary>
    public event GestureHandler? DragCanceled;

    /// <inheritdoc/>
    public override void Handle(in InputEvent input, ref InputContext context)
    {
        if (!input.TryGetValue(out PointerInput pointer))
            return;

        switch (pointer.Kind)
        {
            case PointerEventKind.Press:
                OnPress(pointer, ref context);

                break;
            case PointerEventKind.Move:
                if (_phase != Phase.Idle && pointer.PointerId == _pointerId)
                    OnMove(pointer);

                break;
            case PointerEventKind.Release:
                if (_phase != Phase.Idle && pointer.PointerId == _pointerId && (pointer.Button == _button || pointer.Buttons == PointerButtons.None))
                    OnRelease(pointer);

                break;
            case PointerEventKind.Cancel:
                if (_phase != Phase.Idle && pointer.PointerId == _pointerId)
                    OnCancel(pointer);

                break;
        }
    }

    /// <inheritdoc/>
    protected override void OnDetached()
    {
        _longPress?.Dispose();
        _longPress = null;
        _phase = Phase.Idle;
        _hasClick = false;
    }

    /// <summary>Gets the distance between two points, squared.</summary>
    /// <param name="a">The first point.</param>
    /// <param name="b">The second point.</param>
    /// <returns>The squared distance in physical pixels.</returns>
    private static float DistanceSquared(Point a, Point b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;

        return (dx * dx) + (dy * dy);
    }

    /// <summary>Begins following a press, unless one is being followed already.</summary>
    /// <param name="pointer">The report.</param>
    /// <param name="context">The context of the dispatch.</param>
    private void OnPress(in PointerInput pointer, ref InputContext context)
    {
        if (_phase != Phase.Idle || pointer.Button is not (PointerButtons.Primary or PointerButtons.Secondary))
            return;

        var environment = context.Environment;
        _active = Settings ?? environment.Get<IGestureSettings>();
        _time = environment.Get<TimeProvider>();
        _pressTimestamp = _time.GetTimestamp();
        _phase = Phase.Pending;
        _pointerId = pointer.PointerId;
        _device = pointer.Device;
        _button = pointer.Button;
        _modifiers = pointer.Modifiers;
        _origin = _last = pointer.Position;
        context.CapturePointer();

        if (_device != PointerDevice.Mouse && _button == PointerButtons.Primary)
        {
            _longPress ??= environment.Get<AnimationClock>().CreateWakeUp(this, static (behavior, _) => behavior.OnLongPress());
            _longPress.Schedule(_active.LongPressTime);
        }
    }

    /// <summary>Follows the pointer of the press, and starts or continues a drag.</summary>
    /// <param name="pointer">The report.</param>
    private void OnMove(in PointerInput pointer)
    {
        var delta = new Point(pointer.Position.X - _last.X, pointer.Position.Y - _last.Y);
        _last = pointer.Position;

        if (_phase == Phase.Dragging)
        {
            DragMoved?.Invoke(Make(GestureKind.DragMove, pointer.Position, delta));

            return;
        }

        var threshold = _active!.DragThreshold;
        if (_phase != Phase.Pending || DistanceSquared(pointer.Position, _origin) <= threshold * threshold)
            return;

        _longPress?.Cancel();
        if (_button != PointerButtons.Primary)
        {
            _phase = Phase.Spent;

            return;
        }

        _phase = Phase.Dragging;
        _hasClick = false;
        DragStarted?.Invoke(Make(GestureKind.DragStart, pointer.Position, new Point(pointer.Position.X - _origin.X, pointer.Position.Y - _origin.Y)));
    }

    /// <summary>Ends the press that is being followed, as a click or the end of a drag.</summary>
    /// <param name="pointer">The report.</param>
    private void OnRelease(in PointerInput pointer)
    {
        var phase = _phase;
        _phase = Phase.Idle;
        _longPress?.Cancel();

        var delta = new Point(pointer.Position.X - _last.X, pointer.Position.Y - _last.Y);
        if (phase == Phase.Dragging)
        {
            DragEnded?.Invoke(Make(GestureKind.DragEnd, pointer.Position, delta));
        }
        else if (phase == Phase.Pending && _button == PointerButtons.Secondary)
        {
            SecondaryClicked?.Invoke(Make(GestureKind.SecondaryClick, pointer.Position, delta));
        }
        else if (phase == Phase.Pending)
        {
            Click(pointer.Position, delta);
        }
    }

    /// <summary>Takes the press that is being followed away, and ends a drag.</summary>
    /// <param name="pointer">The report.</param>
    private void OnCancel(in PointerInput pointer)
    {
        var phase = _phase;
        _phase = Phase.Idle;
        _hasClick = false;
        _longPress?.Cancel();

        if (phase == Phase.Dragging)
            DragCanceled?.Invoke(Make(GestureKind.DragCancel, pointer.Position, new Point(pointer.Position.X - _last.X, pointer.Position.Y - _last.Y)));
    }

    /// <summary>Reports a click, and a double click when it follows the remembered click closely enough.</summary>
    /// <param name="position">Where the pointer was released.</param>
    /// <param name="delta">How far the pointer moved since its last report.</param>
    private void Click(Point position, Point delta)
    {
        var settings = _active!;
        var distance = settings.DoubleClickDistance;
        var isDouble = _hasClick
            && _clickDevice == _device
            && _time!.GetElapsedTime(_clickTimestamp, _pressTimestamp) <= settings.DoubleClickTime
            && DistanceSquared(_clickOrigin, _origin) <= distance * distance;

        // The click that completes a double click starts nothing new, so a third one begins a series again.
        (_hasClick, _clickTimestamp, _clickOrigin, _clickDevice) = (!isDouble, _pressTimestamp, _origin, _device);

        Clicked?.Invoke(Make(GestureKind.Click, position, delta, isDouble ? 2 : 1));
        if (isDouble)
            DoubleClicked?.Invoke(Make(GestureKind.DoubleClick, position, delta, 2));
    }

    /// <summary>Reports a long press, when the press that is being followed is still pending.</summary>
    private void OnLongPress()
    {
        if (_phase != Phase.Pending)
            return;

        _phase = Phase.Spent;
        _hasClick = false;
        SecondaryClicked?.Invoke(Make(GestureKind.SecondaryClick, _last, default));
    }

    /// <summary>Makes the report of a gesture of the press that is being followed.</summary>
    /// <param name="kind">The gesture.</param>
    /// <param name="position">Where the pointer is.</param>
    /// <param name="delta">How far the pointer moved.</param>
    /// <param name="clickCount">The number of clicks in a row. The default is <c>0</c>.</param>
    /// <returns>The report.</returns>
    private GestureInput Make(GestureKind kind, Point position, Point delta, int clickCount = 0) =>
        new(kind, position, _origin, delta, _device, _button, _modifiers, clickCount);
}
