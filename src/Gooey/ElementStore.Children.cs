namespace Gooey;

/// <content>Groups, and moving Elements among their siblings.</content>
internal sealed partial class ElementStore
{
    /// <summary>Adds a Group as the last child of a parent.</summary>
    /// <param name="parent">The parent.</param>
    /// <returns>The ID of the new Element.</returns>
    /// <exception cref="InvalidOperationException">The parent was removed.</exception>
    public ElementId AddGroup(ElementId parent)
    {
        var index = Append(parent, ElementKind.Group);

        return new ElementId(index, _generation[index]);
    }

    /// <summary>Moves an Element, with its subtree, to just before one of its siblings.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="sibling">The sibling, which may be the Element itself.</param>
    /// <returns><see langword="true"/> when the Element changed place.</returns>
    /// <exception cref="InvalidOperationException">Either Element was removed.</exception>
    /// <exception cref="ArgumentException">The two Elements have different parents.</exception>
    public bool MoveBefore(ElementId id, ElementId sibling)
    {
        var index = Index(id);
        var next = Index(sibling);
        if (_parent[index] != _parent[next])
            throw new ArgumentException("An Element can be moved only before one of its siblings.", nameof(sibling));

        if (index == next || _nextSibling[index] == next)
            return false;

        Unlink(index);
        Link(index, next);
        MarkSubtreeDamaged(index);
        InvalidateChildren(_parent[index]);

        return true;
    }

    /// <summary>Moves an Element, with its subtree, after all its siblings.</summary>
    /// <param name="id">The Element.</param>
    /// <returns><see langword="true"/> when the Element changed place.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public bool MoveToEnd(ElementId id)
    {
        var index = Index(id);
        if (_nextSibling[index] == None)
            return false;

        Unlink(index);
        Link(index, None);
        MarkSubtreeDamaged(index);
        InvalidateChildren(_parent[index]);

        return true;
    }

    /// <summary>Puts an Element that was taken out of its parent's list of children back into it.</summary>
    /// <param name="index">The index of the Element.</param>
    /// <param name="next">The sibling that follows it, or <see cref="None"/> to make it the last child.</param>
    private void Link(int index, int next)
    {
        var parent = _parent[index];
        var previous = next == None ? _lastChild[parent] : _previousSibling[next];

        _previousSibling[index] = previous;
        _nextSibling[index] = next;
        _paintDirty = true;

        if (previous == None)
            _firstChild[parent] = index;
        else
            _nextSibling[previous] = index;

        if (next == None)
            _lastChild[parent] = index;
        else
            _previousSibling[next] = index;
    }
}
