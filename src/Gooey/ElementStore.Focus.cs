namespace Gooey;

internal sealed partial class ElementStore
{
    /// <summary>Whether an Element can take focus; <see langword="false"/> is the default.</summary>
    private bool[] _focusable = new bool[InitialCapacity];

    /// <summary>Whether an Element is disabled itself; <see langword="false"/> is the default, so a new Element is enabled.</summary>
    private bool[] _disabled = new bool[InitialCapacity];

    /// <summary>Gets whether an Element has focus.</summary>
    public bool HasFocus { get; private set; }

    /// <summary>Gets the Element that has focus, when <see cref="HasFocus"/> is <see langword="true"/>.</summary>
    public ElementId Focused { get; private set; }

    /// <summary>Gets the Element that had focus when it was removed, until the window has told about it, and <see langword="default"/> otherwise.</summary>
    public ElementId FocusRemoved { get; private set; }

    /// <summary>Gets whether a removal took focus away and the window has not told about it yet.</summary>
    public bool IsFocusRemovalPending { get; private set; }

    /// <summary>Gets whether an Element can take focus.</summary>
    /// <param name="id">The Element.</param>
    /// <returns><see langword="true"/> when the Element opted in to focus.</returns>
    public bool IsFocusable(ElementId id) => _focusable[Index(id)];

    /// <summary>Sets whether an Element can take focus.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="value"><see langword="true"/> to let the Element take focus.</param>
    public void SetFocusable(ElementId id, bool value) => _focusable[Index(id)] = value;

    /// <summary>Gets whether an Element is enabled itself, not looking at its ancestors.</summary>
    /// <param name="id">The Element.</param>
    /// <returns><see langword="true"/> unless the Element was disabled.</returns>
    public bool IsEnabled(ElementId id) => !_disabled[Index(id)];

    /// <summary>Sets whether an Element is enabled.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="value"><see langword="false"/> to disable it and everything inside it.</param>
    public void SetEnabled(ElementId id, bool value) => _disabled[Index(id)] = !value;

    /// <summary>Gets whether an Element and all its ancestors are enabled.</summary>
    /// <param name="id">The Element.</param>
    /// <returns><see langword="true"/> when none of them is disabled.</returns>
    public bool IsEnabledInTree(ElementId id)
    {
        for (var i = Index(id); i != None; i = _parent[i])
        {
            if (_disabled[i])
                return false;
        }

        return true;
    }

    /// <summary>Gets whether an Element is another Element or lies below it.</summary>
    /// <param name="ancestor">The Element that may be above.</param>
    /// <param name="id">The Element that may be below.</param>
    /// <returns><see langword="true"/> when <paramref name="id"/> is <paramref name="ancestor"/> or inside it.</returns>
    public bool IsSelfOrBelow(ElementId ancestor, ElementId id)
    {
        if (!IsAlive(ancestor) || !IsAlive(id))
            return false;

        for (var i = id.Index; i != None; i = _parent[i])
        {
            if (i == ancestor.Index)
                return true;
        }

        return ancestor.Index == None;
    }

    /// <summary>Finds the Element that a press on another Element focuses: the nearest one at or above it that can take focus and is enabled.</summary>
    /// <param name="id">The Element that was pressed.</param>
    /// <param name="found">The Element that takes focus.</param>
    /// <returns><see langword="true"/> when there is one.</returns>
    public bool TryFindFocusable(ElementId id, out ElementId found)
    {
        found = default;
        if (!IsAlive(id))
            return false;

        if (!IsEnabledInTree(id))
            return false;

        for (var i = id.Index; i != None; i = _parent[i])
        {
            if (_focusable[i])
            {
                found = new ElementId(i, _generation[i]);

                return true;
            }
        }

        return false;
    }

    /// <summary>Records which Element has focus, or that none has.</summary>
    /// <param name="hasFocus">Whether an Element has focus.</param>
    /// <param name="id">The Element.</param>
    public void SetFocused(bool hasFocus, ElementId id)
    {
        HasFocus = hasFocus;
        Focused = hasFocus ? id : default;
        if (hasFocus)
            NoteGroupFocus(id);
    }

    /// <summary>Forgets that a removal took focus away, after the window told about it.</summary>
    public void AcknowledgeFocusRemoval()
    {
        IsFocusRemovalPending = false;
        FocusRemoved = default;
    }

    /// <summary>Takes focus away from an Element that is being removed, and makes what reuses its index start unfocusable and enabled.</summary>
    /// <param name="index">The index of the Element.</param>
    private void ClearFocus(int index)
    {
        _focusable[index] = false;
        _disabled[index] = false;
        if (HasFocus && Focused.Index == index)
        {
            FocusRemoved = Focused;
            IsFocusRemovalPending = true;
            HasFocus = false;
            Focused = default;
        }

        ClearFocusNavigation(index);
    }

    /// <summary>Grows the columns of focus.</summary>
    /// <param name="capacity">The new capacity.</param>
    private void GrowFocus(int capacity)
    {
        Array.Resize(ref _focusable, capacity);
        Array.Resize(ref _disabled, capacity);
        GrowFocusNavigation(capacity);
    }
}
