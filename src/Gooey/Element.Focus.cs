using Gooey.Input;

namespace Gooey;

public readonly partial struct Element
{
    /// <summary>Gets or sets whether the Element can take focus, which is how it opts in to the keyboard. The default is <see langword="false"/>.</summary>
    /// <remarks>
    /// <para>
    /// A press on a focusable Element, or on an Element inside it, focuses it. Key Input Events go to the focused Element and
    /// bubble up from it. Setting the property to <see langword="false"/> takes focus from the Element.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The Element was removed, or the property is set from a thread other than the UI thread.</exception>
    public bool IsFocusable
    {
        get => _window.Elements.IsFocusable(_id);
        set => _window.SetFocusable(_id, value);
    }

    /// <summary>Gets or sets whether the Element takes part in input. The default is <see langword="true"/>.</summary>
    /// <remarks>
    /// <para>
    /// A disabled Element, and every Element inside it, cannot take focus. Disabling the focused Element, or one above it,
    /// leaves the window with no focus.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The Element was removed, or the property is set from a thread other than the UI thread.</exception>
    public bool IsEnabled
    {
        get => _window.Elements.IsEnabled(_id);
        set => _window.SetEnabled(_id, value);
    }

    /// <summary>Gets whether the Element has keyboard focus.</summary>
    public bool IsFocused => _window.IsFocused(_id);

    /// <summary>Gives the Element keyboard focus.</summary>
    /// <returns><see langword="true"/> when the Element has focus now; <see langword="false"/> when it is not focusable, or it or an Element above it is disabled.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    public bool Focus() => _window.FocusElement(_id);

    /// <summary>Takes keyboard focus from the Element, when it has it, so the window has no focus.</summary>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    public void Blur() => _window.BlurElement(_id);

    /// <summary>Makes the Element focusable and attaches a <see cref="Focusable"/> Behavior that shows its focus.</summary>
    /// <param name="styler">The Styler of the Part that draws the focus, such as the focus ring, which gets <see cref="InteractionState.Focused"/> while the Element has focus; or <see langword="null"/> to style nothing.</param>
    /// <returns>The Behavior, which tells <see cref="Focusable.IsFocused"/>.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    public Focusable AddFocusable(PartStyler? styler = null)
    {
        IsFocusable = true;

        return AddBehavior(new Focusable(styler));
    }
}
