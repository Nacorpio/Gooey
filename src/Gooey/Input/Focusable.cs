namespace Gooey.Input;

/// <summary>A <see cref="Behavior"/> that sets <see cref="InteractionState.Focused"/>, <see cref="InteractionState.FocusVisible"/>, <see cref="InteractionState.InactiveWindow"/> and <see cref="InteractionState.Disabled"/> on <see cref="PartStyler"/>s for its Element.</summary>
/// <remarks>
/// <para>
/// <see cref="Element.AddFocusable(PartStyler?)"/> makes the Element focusable and attaches one. A Part Style then draws
/// the focus: <see cref="InteractionState.Focused"/> is set while the Element has focus, however it got it, and
/// <see cref="InteractionState.FocusVisible"/> is set with it only while the ring is visible, which is how the focus ring
/// appears: it is a Part whose FocusVisible Style fills with the <c>color.focus-ring</c> Token, so no code runs per frame.
/// It never draws and never handles an Input Event.
/// </para>
/// <para>
/// The ring is visible after the keyboard was used last, or on an Element that takes text
/// (<see cref="Element.AcceptsText"/>), and not after a pointer press, as <c>:focus-visible</c> in CSS. While the window
/// is not the active window, the Element keeps focus and the Stylers get InactiveWindow too; both are cleared as the
/// window is activated. Disabling the Element sets Disabled.
/// </para>
/// <para>
/// A Component whose Parts are several Elements, such as a focus ring, a face and a label, passes the Stylers of all of
/// them, so every Part changes with focus.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var ring = setup.AddBox(new Rect(-2f, -2f, 124f, 36f), Color.Black);
/// var ringStyler = setup.Style(ring, ringPart);       // Fills with color.focus-ring while FocusVisible.
/// button.AddFocusable(ringStyler);
/// </code>
/// </example>
public sealed class Focusable : Behavior, IFocusObserver, IEnabledObserver
{
    /// <summary>The Stylers that draw the focus.</summary>
    private readonly PartStyler[] _stylers;

    /// <summary>Whether the Element has focus.</summary>
    private bool _hasFocus;

    /// <summary>Whether the focus ring shows.</summary>
    private bool _isVisible;

    /// <summary>Whether the window is the active window.</summary>
    private bool _isWindowActive = true;

    /// <summary>Creates a Behavior that styles nothing, and only tells <see cref="IsFocused"/>.</summary>
    public Focusable() => _stylers = [];

    /// <summary>Creates a Behavior that sets the focus states of a Styler.</summary>
    /// <param name="styler">The Styler of the Part that shows the focus, such as the focus ring, or <see langword="null"/> to style nothing.</param>
    public Focusable(PartStyler? styler) => _stylers = styler is null ? [] : [styler];

    /// <summary>Creates a Behavior that sets the focus states of several Stylers, one for each Part of a Component.</summary>
    /// <param name="stylers">The Stylers of the Parts that show the focus. The Behavior copies them.</param>
    /// <exception cref="ArgumentNullException"><paramref name="stylers"/> is <see langword="null"/>, or holds <see langword="null"/>.</exception>
    public Focusable(IReadOnlyList<PartStyler> stylers)
    {
        ArgumentNullException.ThrowIfNull(stylers);

        _stylers = new PartStyler[stylers.Count];
        for (var i = 0; i < _stylers.Length; i++)
            _stylers[i] = stylers[i] ?? throw new ArgumentNullException(nameof(stylers), "A Styler is null.");
    }

    /// <summary>Gets whether the Element has focus.</summary>
    public bool IsFocused => _hasFocus;

    /// <summary>Gets whether the focus ring shows: the Element has focus, and the keyboard was used last or the Element takes text.</summary>
    public bool IsFocusVisible => _hasFocus && _isVisible;

    /// <inheritdoc/>
    public override void Handle(in InputEvent input, ref InputContext context)
    {
    }

    /// <inheritdoc/>
    public void OnFocusChanged(bool isFocused)
    {
        _hasFocus = isFocused;
        if (!isFocused)
            _isVisible = false;

        Apply();
    }

    /// <inheritdoc/>
    public void OnFocusVisibleChanged(bool isVisible)
    {
        _isVisible = isVisible;
        Apply();
    }

    /// <inheritdoc/>
    public void OnWindowActiveChanged(bool isActive)
    {
        _isWindowActive = isActive;
        Apply();
    }

    /// <inheritdoc/>
    public void OnEnabledChanged(bool isEnabled)
    {
        foreach (var styler in _stylers)
            styler.Set(InteractionState.Disabled, !isEnabled);
    }

    /// <inheritdoc/>
    protected override void OnDetached()
    {
        _hasFocus = false;
        _isVisible = false;
    }

    /// <summary>Writes the focus states to the Stylers, in one change for each.</summary>
    private void Apply()
    {
        const InteractionState Mask = InteractionState.Focused | InteractionState.FocusVisible | InteractionState.InactiveWindow;

        var state = InteractionState.Idle;
        if (_hasFocus)
        {
            state |= InteractionState.Focused;
            if (_isVisible)
                state |= InteractionState.FocusVisible;

            if (!_isWindowActive)
                state |= InteractionState.InactiveWindow;
        }

        foreach (var styler in _stylers)
            styler.State = (styler.State & ~Mask) | state;
    }
}
