using Gooey.Input;

namespace Gooey.Components;

/// <summary>A <see cref="Behavior"/> that sets <see cref="InteractionState.Hover"/> on the <see cref="PartStyler"/>s of an Element while the mouse pointer is over it, and tells subscribers when it comes and goes.</summary>
/// <remarks>
/// <para>
/// It follows the enter and exit calls of the window (<see cref="Behavior.OnPointerEnter"/>), so the Element is hovered
/// while the pointer is over it or any Element inside it, and a held pointer hovers only inside the Element that holds
/// it. Only the mouse hovers: touch and pen set nothing. A disabled Element is never hovered, and shows
/// <see cref="InteractionState.Disabled"/> instead.
/// </para>
/// <para>
/// It is the part of <see cref="PointerStateBehavior"/> that follows hover, for an Element that is not pressed, such as a
/// row that shows its actions or the owner of a Tooltip. A state change writes the properties of the Stylers that changed
/// and redraws only those Elements. It handles no Input Event and allocates nothing.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var row = setup.AddBox(new Rect(0f, 0f, 200f, 24f), Color.White);
/// var hoverable = row.AddHoverable(setup.Style(row, rowPart));
/// hoverable.Entered += () => ShowActions();
/// </code>
/// </example>
public sealed class Hoverable : Behavior, IEnabledObserver
{
    /// <summary>The Stylers whose Hover state the Behavior sets.</summary>
    private readonly PartStyler[] _stylers;

    /// <summary>Whether the pointer is over the Element.</summary>
    private bool _isHovered;

    /// <summary>Whether neither the Element nor an Element above it is disabled.</summary>
    private bool _isEnabled = true;

    /// <summary>Creates a Behavior that sets the Hover state of the Stylers of the Parts of an Element.</summary>
    /// <param name="stylers">The Stylers of the Parts that change with hover. The Behavior copies them.</param>
    public Hoverable(params ReadOnlySpan<PartStyler> stylers) => _stylers = stylers.ToArray();

    /// <summary>Occurs when the pointer comes over the Element, while it is enabled.</summary>
    public event Action? Entered;

    /// <summary>Occurs when the pointer leaves the Element, or the Element is disabled while it is hovered.</summary>
    public event Action? Exited;

    /// <summary>Gets whether the mouse pointer is over the Element, and the Element is enabled.</summary>
    public bool IsHovered => _isHovered;

    /// <inheritdoc/>
    public override void Handle(in InputEvent input, ref InputContext context)
    {
    }

    /// <inheritdoc/>
    public override void OnPointerEnter(in PointerInput pointer)
    {
        if (!_isEnabled || _isHovered)
            return;

        _isHovered = true;
        Set(InteractionState.Hover, true);
        Entered?.Invoke();
    }

    /// <inheritdoc/>
    public override void OnPointerExit(in PointerInput pointer) => Leave();

    /// <inheritdoc/>
    public void OnEnabledChanged(bool isEnabled)
    {
        _isEnabled = isEnabled;
        if (!isEnabled)
            Leave();

        Set(InteractionState.Disabled, !isEnabled);
    }

    /// <inheritdoc/>
    protected override void OnDetached() => _isHovered = false;

    /// <summary>Clears the hover, when the Element is hovered.</summary>
    private void Leave()
    {
        if (!_isHovered)
            return;

        _isHovered = false;
        Set(InteractionState.Hover, false);
        Exited?.Invoke();
    }

    /// <summary>Sets or clears a state on every Styler.</summary>
    /// <param name="state">The state.</param>
    /// <param name="isSet"><see langword="true"/> to set it.</param>
    private void Set(InteractionState state, bool isSet)
    {
        foreach (var styler in _stylers)
            styler.Set(state, isSet);
    }
}
