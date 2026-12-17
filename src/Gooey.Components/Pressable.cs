using Gooey.Commands;
using Gooey.Input;

namespace Gooey.Components;

/// <summary>A <see cref="Behavior"/> that makes an Element invokable: a click, Enter or Space runs <see cref="Invoked"/>, and the <see cref="PartStyler"/>s of the Element show <see cref="InteractionState.Pressed"/> meanwhile.</summary>
/// <remarks>
/// <para>
/// A press of the primary button, or a touch or pen contact, takes the pointer with <see cref="InputContext.CapturePointer"/>
/// and shows Pressed. Releasing the pointer over the Element, or for touch and pen within the drag threshold of
/// <see cref="IGestureSettings"/> of where it was pressed, invokes it. Moving the mouse away while pressed clears Pressed,
/// and moving back sets it again, as a native button does. Enter invokes the Element when it is focused; Space shows
/// Pressed while it is down and invokes it when it comes up. Losing focus while Space is down, a cancelled pointer and a
/// disabled Element end the press without invoking.
/// </para>
/// <para>
/// It handles the keys it uses, so they do not bubble to a Key Binding or an ancestor, and only for the Element it is
/// attached to when that Element is the focused one. Attach it to a focusable Element: <see cref="Focusable"/> gives it
/// focus and the focus ring. Pointer, Enter, Space and <see cref="Invoke"/> all raise the same <see cref="Invoked"/>
/// event, so a Component connects one handler, such as a <see cref="CommandInvocation"/>.
/// </para>
/// <para>
/// <see cref="Automation"/> declares the role, name and state the Element has for the Automation Tree, as data.
/// Reacting allocates nothing.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var card = setup.AddBox(new Rect(0f, 0f, 160f, 80f), Color.White);
/// card.IsFocusable = true;
/// var pressable = card.AddPressable(setup.Style(card, cardPart));
/// pressable.Name = "Open project";
/// pressable.Invoked += () =&gt; Open();
/// </code>
/// </example>
public sealed class Pressable : Behavior, IEnabledObserver, IFocusObserver
{
    /// <summary>The Stylers whose Pressed state the Behavior sets.</summary>
    private readonly PartStyler[] _stylers;

    /// <summary>Whether a pointer press that this Behavior began is in progress.</summary>
    private bool _isPointerDown;

    /// <summary>The pointer of the press in progress.</summary>
    private int _pointerId;

    /// <summary>The device of the press in progress.</summary>
    private PointerDevice _device;

    /// <summary>Where the press in progress began.</summary>
    private Point _origin;

    /// <summary>The farthest a touch or pen may move from where it was pressed and still invoke.</summary>
    private float _threshold;

    /// <summary>Whether the mouse pointer is over the Element.</summary>
    private bool _isOver;

    /// <summary>Whether Space is down on the Element.</summary>
    private bool _isSpaceDown;

    /// <summary>Whether Enter is down on the Element, so its release is handled too.</summary>
    private bool _isEnterDown;

    /// <summary>Whether the Element has focus.</summary>
    private bool _hasFocus;

    /// <summary>Whether neither the Element nor an Element above it is disabled.</summary>
    private bool _isEnabled = true;

    /// <summary>Whether the Stylers show Pressed.</summary>
    private bool _isShownPressed;

    /// <summary>Creates a Behavior that sets the Pressed state of the Stylers of the Parts of an Element.</summary>
    /// <param name="stylers">The Stylers of the Parts that change while pressed. The Behavior copies them.</param>
    public Pressable(params ReadOnlySpan<PartStyler> stylers) => _stylers = stylers.ToArray();

    /// <summary>Occurs when the Element is invoked by the pointer, Enter, Space or <see cref="Invoke"/>.</summary>
    public event Action? Invoked;

    /// <summary>Gets or sets whether Enter invokes the Element. The default is <see langword="true"/>.</summary>
    /// <remarks>A Checkbox and a Switch set it to <see langword="false"/>, as native ones are toggled by Space only, so Enter reaches a default button or a form.</remarks>
    public bool InvokesOnEnter { get; set; } = true;

    /// <summary>Gets or sets what the Element is for the Automation Tree. The default is <see cref="AutomationRole.Button"/>.</summary>
    public AutomationRole Role { get; set; } = AutomationRole.Button;

    /// <summary>Gets or sets the name that is announced for the Element. The default is <see langword="null"/>, which is none.</summary>
    public string? Name { get; set; }

    /// <summary>Gets whether the Element is being pressed, by the pointer or by Space.</summary>
    public bool IsPressed => _isPointerDown || _isSpaceDown;

    /// <summary>Gets the role, name and state the Element declares for the Automation Tree.</summary>
    public AutomationDeclaration Automation
    {
        get
        {
            var states = AutomationStates.None;
            if (!_isEnabled)
                states |= AutomationStates.Disabled;

            if (IsPressed)
                states |= AutomationStates.Pressed;

            if (_hasFocus)
                states |= AutomationStates.Focused;

            return new(Role, Name, states);
        }
    }

    /// <summary>Invokes the Element, as a click does.</summary>
    /// <returns><see langword="true"/> when the Element is enabled and <see cref="Invoked"/> was raised; <see langword="false"/> when it is disabled.</returns>
    public bool Invoke()
    {
        if (!_isEnabled)
            return false;

        Invoked?.Invoke();

        return true;
    }

    /// <inheritdoc/>
    public override void Handle(in InputEvent input, ref InputContext context)
    {
        if (input.TryGetValue(out PointerInput pointer))
            OnPointer(pointer, ref context);
        else if (input.TryGetValue(out KeyInput key))
            OnKey(key, ref context);
    }

    /// <inheritdoc/>
    public override void OnPointerEnter(in PointerInput pointer)
    {
        _isOver = true;
        Show();
    }

    /// <inheritdoc/>
    public override void OnPointerExit(in PointerInput pointer)
    {
        _isOver = false;
        Show();
    }

    /// <inheritdoc/>
    public void OnEnabledChanged(bool isEnabled)
    {
        _isEnabled = isEnabled;
        if (!isEnabled)
        {
            _isPointerDown = false;
            _isSpaceDown = false;
            Show();
        }

        foreach (var styler in _stylers)
            styler.Set(InteractionState.Disabled, !isEnabled);
    }

    /// <inheritdoc/>
    public void OnFocusChanged(bool isFocused)
    {
        _hasFocus = isFocused;
        if (isFocused || !_isSpaceDown)
            return;

        _isSpaceDown = false;
        Show();
    }

    /// <inheritdoc/>
    protected override void OnDetached()
    {
        _isPointerDown = false;
        _isSpaceDown = false;
        _isEnterDown = false;
        _isOver = false;
        _hasFocus = false;
        _isShownPressed = false;
    }

    /// <summary>Follows a pointer report.</summary>
    /// <param name="pointer">The report.</param>
    /// <param name="context">The context of the dispatch.</param>
    private void OnPointer(in PointerInput pointer, ref InputContext context)
    {
        switch (pointer.Kind)
        {
            case PointerEventKind.Press:
                if (!_isEnabled || _isPointerDown || pointer.Button != PointerButtons.Primary || !context.CapturePointer())
                    break;

                _isPointerDown = true;
                _pointerId = pointer.PointerId;
                _device = pointer.Device;
                _origin = pointer.Position;
                _threshold = pointer.Device == PointerDevice.Mouse ? 0f : context.Environment.Get<IGestureSettings>().DragThreshold;
                Show();

                break;
            case PointerEventKind.Release:
                if (_isPointerDown && pointer.PointerId == _pointerId && pointer.Buttons == PointerButtons.None)
                    EndPointerPress(pointer.Position, invoke: true);

                break;
            case PointerEventKind.Cancel:
                if (_isPointerDown && pointer.PointerId == _pointerId)
                    EndPointerPress(pointer.Position, invoke: false);

                break;
        }
    }

    /// <summary>Follows a keyboard report that is for the Element itself.</summary>
    /// <param name="key">The report.</param>
    /// <param name="context">The context of the dispatch.</param>
    private void OnKey(in KeyInput key, ref InputContext context)
    {
        if (!_isEnabled || context.Target != context.Current || (key.Modifiers & (KeyModifiers.Ctrl | KeyModifiers.Alt | KeyModifiers.Meta)) != 0)
            return;

        if (key.Kind == KeyEventKind.Character)
        {
            if (key.Character.Value == ' ')
                context.Handle();

            return;
        }

        switch (key.Key)
        {
            case Key.Enter when InvokesOnEnter && key.Kind == KeyEventKind.Down:
                context.Handle();
                _isEnterDown = true;
                if (!key.IsRepeat)
                    Invoke();

                break;
            case Key.Enter when InvokesOnEnter && key.Kind == KeyEventKind.Up && _isEnterDown:
                context.Handle();
                _isEnterDown = false;

                break;
            case Key.Space when key.Kind == KeyEventKind.Down:
                context.Handle();
                _isSpaceDown = true;
                Show();

                break;
            case Key.Space when key.Kind == KeyEventKind.Up:
                context.Handle();
                if (!_isSpaceDown)
                    break;

                _isSpaceDown = false;
                Show();
                Invoke();

                break;
        }
    }

    /// <summary>Ends the pointer press in progress.</summary>
    /// <param name="position">Where the pointer was released.</param>
    /// <param name="invoke">Whether the release invokes the Element, when the pointer is still on it.</param>
    private void EndPointerPress(Point position, bool invoke)
    {
        var isOn = _device == PointerDevice.Mouse ? _isOver : Distance(position, _origin) <= _threshold;
        _isPointerDown = false;
        Show();

        if (invoke && isOn)
            Invoke();
    }

    /// <summary>Gets the distance between two points.</summary>
    /// <param name="a">The first point.</param>
    /// <param name="b">The second point.</param>
    /// <returns>The distance in physical pixels.</returns>
    private static float Distance(Point a, Point b) => MathF.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)));

    /// <summary>Writes the Pressed state to the Stylers: the Element is pressed while Space is down, or the pointer is down on it.</summary>
    private void Show()
    {
        var pressed = _isSpaceDown || (_isPointerDown && (_device != PointerDevice.Mouse || _isOver));
        if (pressed == _isShownPressed)
            return;

        _isShownPressed = pressed;
        foreach (var styler in _stylers)
            styler.Set(InteractionState.Pressed, pressed);
    }
}
