namespace Gooey;

/// <content>
/// Flow direction. Each Element may set one, and the others take it from the nearest ancestor that did. It decides only
/// where <see cref="Arrange"/> puts the start of a line, so nothing is measured again when it changes.
/// </content>
internal sealed partial class ElementStore
{
    /// <summary>The flow direction each Element set, or <see cref="FlowDirection.Inherit"/>.</summary>
    private FlowDirection[] _flow = new FlowDirection[InitialCapacity];

    /// <summary>Gets the flow direction an Element set.</summary>
    /// <param name="id">The Element, or <see cref="ElementId.Root"/> for the window.</param>
    /// <returns>The flow direction, which is <see cref="FlowDirection.Inherit"/> where it set none.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public FlowDirection Flow(ElementId id) => _flow[Index(id)];

    /// <summary>Changes the flow direction of an Element, and has every layout below it place its children again.</summary>
    /// <param name="id">The Element, or <see cref="ElementId.Root"/> for the window.</param>
    /// <param name="flow">The flow direction.</param>
    /// <returns><see langword="true"/> when it is another than before.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public bool SetFlow(ElementId id, FlowDirection flow)
    {
        var index = Index(id);
        if (_flow[index] == flow)
            return false;

        _flow[index] = flow;
        Record(index, InvalidationReason.LayoutChanged);

        // Sizes stay as they are, but every layout below places its children on the other side, so each must run again.
        var i = index;
        while (true)
        {
            if (_layout[i] is not null)
            {
                _needsArrange[i] = true;
                Enqueue(i);
            }

            if (_firstChild[i] != None)
            {
                i = _firstChild[i];
                continue;
            }

            while (i != index && _nextSibling[i] == None)
                i = _parent[i];

            if (i == index)
                break;

            i = _nextSibling[i];
        }

        return true;
    }

    /// <summary>Gets whether the children of an Element flow from the right edge to the left.</summary>
    /// <param name="index">The index of the Element, or <c>0</c> for the window.</param>
    /// <returns><see langword="true"/> when it or its nearest ancestor with a flow direction set <see cref="FlowDirection.Rtl"/>.</returns>
    private bool IsFlowReversed(int index)
    {
        for (var i = index; ; i = _parent[i])
        {
            if (_flow[i] != FlowDirection.Inherit)
                return _flow[i] == FlowDirection.Rtl;

            if (i == None)
                return false;
        }
    }
}
