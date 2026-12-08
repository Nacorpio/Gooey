namespace Gooey.Input;

/// <summary>A <see cref="Behavior"/> that sets <see cref="InteractionState.Focused"/>, <see cref="InteractionState.InactiveWindow"/> and <see cref="InteractionState.Disabled"/> on a <see cref="PartStyler"/> for its Element.</summary>
/// <remarks>
/// <para>
/// <see cref="Element.AddFocusable(PartStyler?)"/> makes the Element focusable and attaches one. The Part Style of the
/// Styler then draws the Focused state, which is how the focus ring appears: it is a Part whose Focused Style fills with
/// the <c>color.focus-ring</c> Token, so no code runs per frame. It never draws and never handles an Input Event.
/// </para>
/// <para>
/// Focused is set only while the ring is visible: after the keyboard was used last, or on an Element that takes text
/// (<see cref="Element.AcceptsText"/>), and not after a pointer press. While the window is not the active window, the
/// Element keeps focus and the Styler gets InactiveWindow too; both are cleared as the window is activated. Disabling the
/// Element sets Disabled.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var ring = setup.AddBox(new Rect(-2f, -2f, 124f, 36f), Color.Black);
/// var ringStyler = setup.Style(ring, ringPart);       // Fills with color.focus-ring while Focused.
/// button.AddFocusable(ringStyler);
/// </code>
/// </example>
public sealed class Focusable : Behavior, IFocusObserver, IEnabledObserver
{
    /// <summary>The Styler that draws the focus, or <see langword="null"/>.</summary>
    private readonly PartStyler? _styler;

    /// <summary>Whether the Element has focus.</summary>
    private bool _hasFocus;

    /// <summary>Whether the focus ring shows.</summary>
    private bool _isVisible;

    /// <summary>Whether the window is the active window.</summary>
    private bool _isWindowActive = true;

    /// <summary>Creates a Behavior that styles nothing, and only tells <see cref="IsFocused"/>.</summary>
    public Focusable()
    {
    }

    /// <summary>Creates a Behavior that sets the Focused state of a Styler.</summary>
    /// <param name="styler">The Styler of the Part that shows the focus, such as the focus ring, or <see langword="null"/> to style nothing.</param>
    public Focusable(PartStyler? styler) => _styler = styler;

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
    public void OnEnabledChanged(bool isEnabled) => _styler?.Set(InteractionState.Disabled, !isEnabled);

    /// <inheritdoc/>
    protected override void OnDetached()
    {
        _hasFocus = false;
        _isVisible = false;
    }

    /// <summary>Writes the focus states to the Styler.</summary>
    private void Apply()
    {
        if (_styler is null)
            return;

        _styler.Set(InteractionState.Focused, _hasFocus && _isVisible);
        _styler.Set(InteractionState.InactiveWindow, _hasFocus && !_isWindowActive);
    }
}
