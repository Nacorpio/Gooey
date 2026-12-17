using Gooey.Commands;
using Gooey.Input;

namespace Gooey;

public sealed partial class Window
{
    /// <summary>Whether the window is the active window.</summary>
    private bool _isActive = true;

    /// <summary>Whether the keyboard was used after the pointer last pressed, which makes the focus ring show.</summary>
    private bool _focusVisible;

    /// <summary>Gets whether the window is the active window, the one the user is working in.</summary>
    /// <remarks>
    /// <para>
    /// A window starts active. While it is not, the focused Element keeps focus and its Behaviors that implement
    /// <see cref="IFocusObserver"/> are told, so <see cref="Focusable"/> sets <see cref="InteractionState.InactiveWindow"/>.
    /// Deactivation also cancels a pointer capture with <see cref="CancelPointerCapture"/>.
    /// </para>
    /// </remarks>
    public bool IsActive => _isActive;

    /// <summary>Gets whether the focus ring of the focused Element shows: the keyboard was used since the pointer last pressed, or the Element takes text.</summary>
    /// <returns><see langword="false"/> when no Element has focus.</returns>
    public bool IsFocusVisible
    {
        get
        {
            SyncFocus();

            return Elements.HasFocus && (_focusVisible || Elements.AcceptsText(Elements.Focused));
        }
    }

    /// <summary>Moves focus along the Tab order, as Tab and Shift+Tab do.</summary>
    /// <param name="direction">Where to move: the stop after or before the focused Element, which wrap around, or the first or last stop.</param>
    /// <returns><see langword="true"/> when an Element has focus after the call and it is the one that was asked for; <see langword="false"/> when there is no stop.</returns>
    /// <remarks>
    /// <para>
    /// The stops are the focusable Elements that are enabled and shown, ordered by <see cref="Element.FocusOrder"/> and
    /// then by tree order. A focus scope of kind <see cref="FocusScopeKind.Group"/> is one stop, and while the focused Element is inside
    /// a <see cref="FocusScopeKind.Trap"/> only the Elements of the trap are stops. The window calls it for a Tab key that nothing handled,
    /// and a Behavior or Interceptor that wants another order handles the key itself and calls it, or sets focus directly. Focus
    /// moved this way shows the focus ring and scrolls the Element into view.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    public bool MoveFocus(FocusDirection direction)
    {
        VerifyUiThread();
        SyncFocus();

        if (!Elements.TryFindTabStop(Elements.Focused, Elements.HasFocus, direction, out var target))
            return false;

        SetFocusVisible(true);
        SetFocus(true, target);
        Reveal(target);

        return true;
    }

    /// <summary>Moves focus among the Elements of the focus scope of kind group that holds the focused Element, as the arrow keys do.</summary>
    /// <param name="direction">Where to move. Focus does not wrap around the group.</param>
    /// <returns><see langword="true"/> when focus moved; <see langword="false"/> when no group holds the focused Element or there is no stop that way.</returns>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    public bool MoveFocusInGroup(FocusDirection direction)
    {
        VerifyUiThread();
        SyncFocus();

        if (!Elements.HasFocus || !Elements.TryFindGroupStop(Elements.Focused, direction, out var target))
            return false;

        SetFocusVisible(true);
        SetFocus(true, target);
        Reveal(target);

        return true;
    }

    /// <summary>Handles the activation of the window by the platform.</summary>
    /// <param name="isActive">Whether the window is the active window now.</param>
    private void OnActivationChanged(bool isActive)
    {
        if (IsClosed || _isActive == isActive)
            return;

        _isActive = isActive;

        // A press that began in a window the user left cannot be released in it.
        if (!isActive)
            CancelPointerCapture();

        SyncFocus();
        if (Elements.HasFocus)
            NotifyActive(Elements.Focused);
    }

    /// <summary>Sets whether the keyboard was used since the pointer last pressed, and tells the focused Element when its ring shows or hides.</summary>
    /// <param name="value"><see langword="true"/> after keyboard use.</param>
    private void SetFocusVisible(bool value)
    {
        if (_focusVisible == value)
            return;

        _focusVisible = value;
        if (Elements.HasFocus && !Elements.AcceptsText(Elements.Focused))
            NotifyFocusVisible(Elements.Focused);
    }

    /// <summary>Moves focus for a key that no handler took: Tab and Shift+Tab along the Tab order, and the arrow, Home and End keys inside a group.</summary>
    /// <param name="key">The key report, which is a key down.</param>
    private void NavigateWithKey(in KeyInput key)
    {
        if ((key.Modifiers & (KeyModifiers.Ctrl | KeyModifiers.Alt)) != 0)
            return;

        if (key.Key == Key.Tab)
        {
            MoveFocus((key.Modifiers & KeyModifiers.Shift) != 0 ? FocusDirection.Previous : FocusDirection.Next);

            return;
        }

        if ((key.Modifiers & KeyModifiers.Shift) != 0 || !Elements.HasFocus)
            return;

        switch (key.Key)
        {
            case Key.Left or Key.Up:
                MoveFocusInGroup(FocusDirection.Previous);
                break;
            case Key.Right or Key.Down:
                MoveFocusInGroup(FocusDirection.Next);
                break;
            case Key.Home:
                MoveFocusInGroup(FocusDirection.First);
                break;
            case Key.End:
                MoveFocusInGroup(FocusDirection.Last);
                break;
        }
    }

    /// <summary>Sets the place of an Element in the Tab order.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="order">The place.</param>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    internal void SetFocusOrder(ElementId id, int order)
    {
        VerifyUiThread();

        Elements.SetFocusOrder(id, order);
    }

    /// <summary>Sets whether an Element takes text.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="value"><see langword="true"/> when its focus ring shows after a pointer press too.</param>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    internal void SetAcceptsText(ElementId id, bool value)
    {
        VerifyUiThread();

        Elements.SetAcceptsText(id, value);
        if (IsFocused(id) && !_focusVisible)
            NotifyFocusVisible(id);
    }

    /// <summary>Sets whether an Element asks for focus when it can take it.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="value"><see langword="true"/> to ask.</param>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    internal void SetFocusOnMount(ElementId id, bool value)
    {
        VerifyUiThread();

        Elements.SetFocusOnMount(id, value);
        FocusIfAsked(id);
    }

    /// <summary>Gives focus to an Element that asked for it, once, when it is focusable and enabled.</summary>
    /// <param name="id">The Element.</param>
    private void FocusIfAsked(ElementId id)
    {
        if (!Elements.GetFocusOnMount(id) || !Elements.IsFocusable(id) || !Elements.IsEnabledInTree(id))
            return;

        Elements.SetFocusOnMount(id, false);
        FocusElement(id);
    }

    /// <summary>Sets the kind of focus scope an Element is, moving focus into a trap that starts and back out of one that ends.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="kind">The kind.</param>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    internal void SetFocusScope(ElementId id, FocusScopeKind kind)
    {
        VerifyUiThread();
        SyncFocus();

        var old = Elements.GetFocusScope(id);
        if (old == kind)
            return;

        var hadRestore = Elements.TryGetTrapRestore(id, out var restore);
        Elements.SetFocusScope(id, kind);
        if (kind == FocusScopeKind.Trap)
        {
            var isInside = Elements.HasFocus && Elements.IsSelfOrBelow(id, Elements.Focused);
            Elements.SetTrapRestore(id, Elements.HasFocus && !isInside, Elements.Focused);
            if (!isInside && Elements.TryFindFirstStop(id, out var first))
            {
                SetFocus(true, first);
                Reveal(first);
            }
        }
        else if (old == FocusScopeKind.Trap)
        {
            // Focus returns only from inside the scope, so a user who moved on is not pulled back.
            var isInside = Elements.HasFocus && Elements.IsSelfOrBelow(id, Elements.Focused);
            if (hadRestore && (isInside || !Elements.HasFocus) && Elements.IsAlive(restore) && Elements.IsFocusable(restore) && Elements.IsEnabledInTree(restore))
                FocusElement(restore);
        }
    }

    /// <summary>Scrolls the scrolling Elements above an Element so that it is in view.</summary>
    /// <param name="id">The Element.</param>
    /// <returns><see langword="true"/> when something scrolled.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    internal bool Reveal(ElementId id)
    {
        VerifyUiThread();
        Elements.VerifyAlive(id);
        UpdateLayout();

        if (!Elements.ScrollIntoView(id))
            return false;

        RequestFrame();

        return true;
    }

    /// <summary>Tells the Behaviors of an Element whether its focus ring shows.</summary>
    /// <param name="id">The Element.</param>
    private void NotifyFocusVisible(ElementId id)
    {
        if (Elements.HandlersOf(id) is not { } handlers)
            return;

        var isVisible = _focusVisible || Elements.AcceptsText(id);
        foreach (var behavior in handlers.Behaviors)
        {
            if (behavior is IFocusObserver observer)
                observer.OnFocusVisibleChanged(isVisible);
        }
    }

    /// <summary>Tells the Behaviors of an Element whether the window is the active window.</summary>
    /// <param name="id">The Element.</param>
    private void NotifyActive(ElementId id)
    {
        if (Elements.HandlersOf(id) is not { } handlers)
            return;

        foreach (var behavior in handlers.Behaviors)
        {
            if (behavior is IFocusObserver observer)
                observer.OnWindowActiveChanged(_isActive);
        }
    }

    /// <summary>Tells the Behaviors of an Element and of the Elements inside it whether they are enabled.</summary>
    /// <param name="id">The Element whose <see cref="Element.IsEnabled"/> was set.</param>
    private void NotifyEnabled(ElementId id)
    {
        if (Elements.HandlerElementCount == 0)
            return;

        for (var node = Elements.NextOfSubtree(ElementStore.End, id.Index); node != ElementStore.End; node = Elements.NextOfSubtree(node, id.Index))
        {
            var current = Elements.IdAt(node);
            if (Elements.HandlersOf(current) is not { } handlers)
                continue;

            var isEnabled = Elements.IsEnabledInTree(current);
            foreach (var behavior in handlers.Behaviors)
            {
                if (behavior is IEnabledObserver observer)
                    observer.OnEnabledChanged(isEnabled);
            }
        }
    }
}
