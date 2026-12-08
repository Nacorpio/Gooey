namespace Gooey.Input;

/// <summary>A <see cref="Behavior"/> that sets <see cref="InteractionState.Focused"/> on a <see cref="PartStyler"/> while its Element has focus.</summary>
/// <remarks>
/// <para>
/// <see cref="Element.AddFocusable(PartStyler?)"/> makes the Element focusable and attaches one. The Part Style of the
/// Styler then draws the Focused state, which is how the focus ring appears: it is a Part whose Focused Style fills with
/// the <c>color.focus-ring</c> Token, so no code runs per frame. It never draws and never handles an Input Event.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var ring = setup.AddBox(new Rect(-2f, -2f, 124f, 36f), Color.Black);
/// var ringStyler = setup.Style(ring, ringPart);       // Fills with color.focus-ring while Focused.
/// button.AddFocusable(ringStyler);
/// </code>
/// </example>
public sealed class Focusable : Behavior, IFocusObserver
{
    /// <summary>The Styler that draws the focus, or <see langword="null"/>.</summary>
    private readonly PartStyler? _styler;

    /// <summary>Creates a Behavior that styles nothing, and only tells <see cref="IsFocused"/>.</summary>
    public Focusable()
    {
    }

    /// <summary>Creates a Behavior that sets the Focused state of a Styler.</summary>
    /// <param name="styler">The Styler of the Part that shows the focus, such as the focus ring, or <see langword="null"/> to style nothing.</param>
    public Focusable(PartStyler? styler) => _styler = styler;

    /// <summary>Gets whether the Element has focus.</summary>
    public bool IsFocused { get; private set; }

    /// <inheritdoc/>
    public override void Handle(in InputEvent input, ref InputContext context)
    {
    }

    /// <inheritdoc/>
    public void OnFocusChanged(bool isFocused)
    {
        IsFocused = isFocused;
        _styler?.Set(InteractionState.Focused, isFocused);
    }

    /// <inheritdoc/>
    protected override void OnDetached() => IsFocused = false;
}
