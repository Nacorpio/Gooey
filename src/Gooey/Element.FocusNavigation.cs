using Gooey.Input;

namespace Gooey;

public readonly partial struct Element
{
    /// <summary>Gets or sets where the Element is in the Tab order. The default is <c>0</c>.</summary>
    /// <remarks>
    /// <para>
    /// Tab moves focus to the focusable Element with the next higher order, and among Elements with the same order in tree
    /// order. Give an Element a negative order to put it before the others, and a positive one to put it after. A focus
    /// scope of kind group takes the order of the Element that is the scope.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The Element was removed, or the property is set from a thread other than the UI thread.</exception>
    public int FocusOrder
    {
        get => _window.Elements.GetFocusOrder(_id);
        set => _window.SetFocusOrder(_id, value);
    }

    /// <summary>Gets or sets how the Element groups the focusable Elements inside it. The default is <see cref="FocusScopeKind.None"/>.</summary>
    /// <remarks>
    /// <para>
    /// A <see cref="FocusScopeKind.Group"/> is one stop of the Tab order, and the arrow keys move focus among its Elements. A
    /// <see cref="FocusScopeKind.Trap"/> keeps Tab inside it and moves focus in when it is set; when it is reset or the Element is removed
    /// with the focused Element inside, focus returns to the Element that had it before.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The Element was removed, or the property is set from a thread other than the UI thread.</exception>
    public FocusScopeKind FocusScope
    {
        get => _window.Elements.GetFocusScope(_id);
        set => _window.SetFocusScope(_id, value);
    }

    /// <summary>Gets or sets whether the Element takes text, so its focus ring shows after a pointer press too. The default is <see langword="false"/>.</summary>
    /// <exception cref="InvalidOperationException">The Element was removed, or the property is set from a thread other than the UI thread.</exception>
    public bool AcceptsText
    {
        get => _window.Elements.AcceptsText(_id);
        set => _window.SetAcceptsText(_id, value);
    }

    /// <summary>Gets or sets whether the Element asks for focus as soon as it is focusable and enabled. The default is <see langword="false"/>.</summary>
    /// <remarks>
    /// <para>
    /// A Component sets it in its setup, so its Element takes focus when it is mounted. The request is used once and then
    /// cleared, so the Element does not take focus again when it is re-enabled.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The Element was removed, or the property is set from a thread other than the UI thread.</exception>
    public bool FocusOnMount
    {
        get => _window.Elements.GetFocusOnMount(_id);
        set => _window.SetFocusOnMount(_id, value);
    }

    /// <summary>Scrolls the scrolling Elements above the Element so that it is in view.</summary>
    /// <returns><see langword="true"/> when something scrolled.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    public bool ScrollIntoView() => _window.Reveal(_id);
}
