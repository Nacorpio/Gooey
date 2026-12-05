namespace Gooey;

/// <content>Emptying an Element so Hot Reload can mount a Component into it again.</content>
internal sealed partial class ElementStore
{
    /// <summary>The index of the emptied Element that has not been filled again, or <see cref="None"/>.</summary>
    private int _emptied;

    /// <summary>Whether the next Element added beside the emptied one takes its place.</summary>
    private bool _isOffered;

    /// <summary>Removes everything below an Element and everything it draws and is bound to, leaving an empty Group with the same ID at the same place.</summary>
    /// <param name="id">The Element, which is not the root and whose Components are unmounted.</param>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public void Empty(ElementId id)
    {
        var index = Index(id);
        while (_firstChild[index] != None)
            Remove(new ElementId(_firstChild[index], _generation[_firstChild[index]]));

        Clear(index);
        _kind[index] = ElementKind.Group;
        _environment[index] = _environment[_parent[index]];
        _emptied = index;
        InvalidateChildren(_parent[index]);
    }

    /// <summary>Lets the next Element added to the parent of the emptied Element fill it.</summary>
    public void OfferEmptied() => _isOffered = true;

    /// <summary>Ends an offer that no Element took up.</summary>
    public void WithdrawEmptied() => _isOffered = false;

    /// <summary>Leaves the emptied Element as it is from now on.</summary>
    public void ForgetEmptied()
    {
        _emptied = None;
        _isOffered = false;
    }

    /// <summary>Gets the parent of an Element.</summary>
    /// <param name="id">The Element, which is not the root.</param>
    /// <returns>The parent, or <see cref="ElementId.Root"/> for the window.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public ElementId Parent(ElementId id)
    {
        var parent = _parent[Index(id)];

        return new ElementId(parent, _generation[parent]);
    }

    /// <summary>Lists every Element in tree order: a parent before its children, and earlier siblings before later ones.</summary>
    /// <returns>The IDs, without the root.</returns>
    public List<ElementId> InTreeOrder()
    {
        List<ElementId> elements = [];
        for (var i = _firstChild[None]; i != None; i = Following(i))
            elements.Add(new ElementId(i, _generation[i]));

        return elements;
    }

    /// <summary>Fills the emptied Element instead of adding one, if it is offered to a new Element of its parent.</summary>
    /// <param name="parent">The index of the parent of the new Element.</param>
    /// <param name="kind">The kind of the new Element.</param>
    /// <param name="index">The index of the filled Element.</param>
    /// <returns><see langword="true"/> when the emptied Element is the new one.</returns>
    private bool TryFillEmptied(int parent, ElementKind kind, out int index)
    {
        index = _emptied;
        if (!_isOffered || index == None || _parent[index] != parent)
            return false;

        _kind[index] = kind;
        _environment[index] = _environment[parent];
        _damaged[index] = true;
        ForgetEmptied();
        InvalidateChildren(parent);

        return true;
    }
}
