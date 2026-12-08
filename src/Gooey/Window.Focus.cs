using Gooey.Input;

namespace Gooey;

public sealed partial class Window
{
    /// <summary>Occurs after focus moved to another Element, or was lost.</summary>
    /// <remarks>
    /// <para>
    /// It is raised on the UI thread, after <see cref="FocusedElement"/> changed and after the
    /// <see cref="IFocusObserver"/> Behaviors of the two Elements were told. Subscribing allocates once and raising it
    /// allocates nothing. When the focused Element is removed, <see cref="FocusChange.Previous"/> is that Element and
    /// <see cref="FocusChange.Current"/> is <see langword="null"/>.
    /// </para>
    /// </remarks>
    public event FocusChangedHandler? FocusChanged;

    /// <summary>Gets the Element that has keyboard focus, or <see langword="null"/> when none has.</summary>
    /// <remarks>
    /// <para>
    /// A window has at most one focused Element. Key Input Events go to it, and to the root while none has focus. Focus
    /// is lost when the Element is removed, disabled or made unfocusable, and when the user presses somewhere that is
    /// not inside a focusable Element.
    /// </para>
    /// </remarks>
    public Element? FocusedElement
    {
        get
        {
            SyncFocus();

            return Elements.HasFocus ? new Element(this, Elements.Focused) : null;
        }
    }

    /// <summary>Takes focus away from the focused Element, so the window has no focus.</summary>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    public void ClearFocus()
    {
        VerifyUiThread();

        SetFocus(false, default);
    }

    /// <summary>Gets whether an Element has focus.</summary>
    /// <param name="id">The Element.</param>
    /// <returns><see langword="true"/> when it is the focused Element.</returns>
    internal bool IsFocused(ElementId id)
    {
        SyncFocus();

        return Elements.HasFocus && Elements.Focused == id;
    }

    /// <summary>Sets whether an Element can take focus, and takes focus from it when it cannot.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="value"><see langword="true"/> to let the Element take focus.</param>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    internal void SetFocusable(ElementId id, bool value)
    {
        VerifyUiThread();

        Elements.SetFocusable(id, value);
        if (!value && IsFocused(id))
            SetFocus(false, default);
        else if (value)
            FocusIfAsked(id);
    }

    /// <summary>Sets whether an Element is enabled, and takes focus from it, or from an Element inside it, when it is disabled.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="value"><see langword="false"/> to disable it and everything inside it.</param>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    internal void SetEnabled(ElementId id, bool value)
    {
        VerifyUiThread();

        Elements.SetEnabled(id, value);
        NotifyEnabled(id);
        SyncFocus();
        if (!value && Elements.HasFocus && Elements.IsSelfOrBelow(id, Elements.Focused))
            SetFocus(false, default);
        else if (value)
            FocusIfAsked(id);
    }

    /// <summary>Gives focus to an Element.</summary>
    /// <param name="id">The Element.</param>
    /// <returns><see langword="true"/> when the Element has focus now; <see langword="false"/> when it cannot take focus because it is not focusable, or it or an Element above it is disabled.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    internal bool FocusElement(ElementId id)
    {
        VerifyUiThread();

        if (!Elements.IsFocusable(id) || !Elements.IsEnabledInTree(id))
            return false;

        SetFocus(true, id);
        Reveal(id);

        return true;
    }

    /// <summary>Takes focus from an Element when it has it.</summary>
    /// <param name="id">The Element.</param>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    internal void BlurElement(ElementId id)
    {
        VerifyUiThread();

        if (IsFocused(id))
            SetFocus(false, default);
    }

    /// <summary>Tells about a removal that took focus away, which the Element store only notes.</summary>
    private void SyncFocus()
    {
        if (!Elements.IsFocusRemovalPending)
            return;

        var removed = Elements.FocusRemoved;
        Elements.AcknowledgeFocusRemoval();
        FocusChanged?.Invoke(this, new FocusChange(new Element(this, removed), null));

        // A trap that went with the focused Element hands focus back to the Element that had it before.
        if (Elements.TakePendingRestore(out var restore) && Elements.IsAlive(restore) && Elements.IsFocusable(restore) && Elements.IsEnabledInTree(restore))
            SetFocus(true, restore);
    }

    /// <summary>Moves focus, and tells the Behaviors of the two Elements and the subscribers.</summary>
    /// <param name="hasFocus">Whether an Element gets focus.</param>
    /// <param name="id">The Element that gets focus.</param>
    private void SetFocus(bool hasFocus, ElementId id)
    {
        SyncFocus();

        var hadFocus = Elements.HasFocus;
        var previous = Elements.Focused;
        if (hasFocus == hadFocus && (!hasFocus || previous == id))
            return;

        Elements.SetFocused(hasFocus, id);
        if (hadFocus)
            Notify(previous, false);

        if (hasFocus)
        {
            Notify(id, true);
            NotifyFocusVisible(id);
            if (!_isActive)
                NotifyActive(id);
        }

        FocusChanged?.Invoke(this, new FocusChange(hadFocus ? new Element(this, previous) : null, hasFocus ? new Element(this, id) : null));
    }

    /// <summary>Tells the Behaviors of an Element that it gained or lost focus.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="isFocused">Whether it has focus now.</param>
    private void Notify(ElementId id, bool isFocused)
    {
        if (Elements.HandlersOf(id) is not { } handlers)
            return;

        foreach (var behavior in handlers.Behaviors)
        {
            if (behavior is IFocusObserver observer)
                observer.OnFocusChanged(isFocused);
        }
    }

    /// <summary>Moves focus for a press: to the nearest focusable Element at or above the one pressed, and to none when there is none.</summary>
    /// <param name="hit">Whether the press hit an Element.</param>
    /// <param name="id">The Element that was pressed.</param>
    private void FocusForPress(bool hit, ElementId id)
    {
        // The ring of what the press focuses is not wanted after a pointer press, and that of what had focus goes too.
        SetFocusVisible(false);
        if (hit && Elements.TryFindFocusable(id, out var focusable))
            SetFocus(true, focusable);
        else
            SetFocus(false, default);
    }

    /// <summary>Sends a keyboard report to the focused Element, or to the root when none has focus.</summary>
    /// <param name="input">The Input Event.</param>
    private void OnKey(in InputEvent input)
    {
        SyncFocus();

        var isDown = input.TryGetValue(out KeyInput key) && key.Kind == KeyEventKind.Down;
        if (isDown && key.Key is not (Key.Shift or Key.Control or Key.Alt or Key.Meta))
            SetFocusVisible(true);

        var handled = Dispatch(input, Elements.HasFocus ? Elements.Focused : ElementId.Root);
        if (isDown && !handled)
            NavigateWithKey(key);
    }
}
