namespace Gooey.Input;

/// <summary>A <see cref="Behavior"/> that sets <see cref="InteractionState.Hover"/> and <see cref="InteractionState.Pressed"/> on a <see cref="PartStyler"/> as the pointer moves over its Element and presses it.</summary>
/// <remarks>
/// <para>
/// The mouse sets Hover when it enters the Element or one of its descendants, and clears it when it leaves. A press
/// with any device sets Pressed, and the Behavior takes the pointer with <see cref="InputContext.CapturePointer"/>, so
/// the press ends on the Element even when the pointer left it. Pressed is cleared when the last button is released, or
/// when the pointer is taken away with <see cref="PointerEventKind.Cancel"/>, as when the window is deactivated.
/// </para>
/// <para>
/// Touch and pen set Pressed only, never Hover. While the Styler has <see cref="InteractionState.Disabled"/>, the
/// Element does not react: it sets neither state and does not take the pointer. The Behavior lets the event continue
/// to the ancestors, so a pressable Element inside another one works.
/// </para>
/// <para>
/// Setting a state invalidates the Element with <see cref="InvalidationReason.InteractionStateChanged"/>, and only when
/// the state changed. The Behavior runs when an event arrives and allocates nothing.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var styler = setup.Style(box, tokens.Button);
/// box.AddBehavior(new PointerStateBehavior(styler));
///
/// styler.Set(InteractionState.Disabled, true);   // The Element shows its disabled Style and ignores the pointer.
/// </code>
/// </example>
public sealed class PointerStateBehavior : Behavior, IEnabledObserver
{
    /// <summary>The Styler whose state the Behavior sets.</summary>
    private readonly PartStyler _styler;

    /// <summary>Whether a press that this Behavior began is in progress.</summary>
    private bool _isPressed;

    /// <summary>The pointer of the press in progress.</summary>
    private int _pressedPointer;

    /// <summary>Creates a Behavior that sets the state of a Styler.</summary>
    /// <param name="styler">The Styler of the Element's Part.</param>
    /// <exception cref="ArgumentNullException"><paramref name="styler"/> is <see langword="null"/>.</exception>
    public PointerStateBehavior(PartStyler styler)
    {
        ArgumentNullException.ThrowIfNull(styler);

        _styler = styler;
    }

    /// <summary>Gets the Styler whose state the Behavior sets.</summary>
    public PartStyler Styler => _styler;

    /// <summary>Gets whether a press that this Behavior began is in progress.</summary>
    public bool IsPressed => _isPressed;

    /// <inheritdoc/>
    public override void Handle(in InputEvent input, ref InputContext context)
    {
        if (!input.TryGetValue(out PointerInput pointer))
            return;

        var disabled = (_styler.State & InteractionState.Disabled) != 0;
        switch (pointer.Kind)
        {
            case PointerEventKind.Press:
                if (disabled || _isPressed)
                    break;

                _isPressed = true;
                _pressedPointer = pointer.PointerId;
                _styler.Set(InteractionState.Pressed, true);
                context.CapturePointer();

                break;
            case PointerEventKind.Release:
                if (_isPressed && pointer.PointerId == _pressedPointer && pointer.Buttons == PointerButtons.None)
                    EndPress();

                break;
            case PointerEventKind.Cancel:
                if (_isPressed && pointer.PointerId == _pressedPointer)
                    EndPress();

                break;
        }
    }

    /// <inheritdoc/>
    public override void OnPointerEnter(in PointerInput pointer)
    {
        if ((_styler.State & InteractionState.Disabled) == 0)
            _styler.Set(InteractionState.Hover, true);
    }

    /// <inheritdoc/>
    public override void OnPointerExit(in PointerInput pointer) => _styler.Set(InteractionState.Hover, false);

    /// <inheritdoc/>
    /// <remarks>Disabling the Element sets <see cref="InteractionState.Disabled"/>, and ends a press in progress and clears Hover.</remarks>
    public void OnEnabledChanged(bool isEnabled)
    {
        _styler.Set(InteractionState.Disabled, !isEnabled);
        if (isEnabled)
            return;

        _styler.Set(InteractionState.Hover, false);
        if (_isPressed)
            EndPress();
    }

    /// <inheritdoc/>
    protected override void OnDetached() => _isPressed = false;

    /// <summary>Ends the press in progress and clears Pressed.</summary>
    private void EndPress()
    {
        _isPressed = false;
        _styler.Set(InteractionState.Pressed, false);
    }
}
