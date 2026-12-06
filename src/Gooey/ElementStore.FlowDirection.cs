namespace Gooey;

/// <content>
/// Flow directions. Each Element keeps the one it was given and whether its flow is mirrored, which it takes from its
/// parent unless it was given one. Layouts work in logical directions throughout, so a change only has the layouts it
/// reaches place their children again.
/// </content>
internal sealed partial class ElementStore
{
    /// <summary>The flow direction each Element was given.</summary>
    private FlowDirection[] _flow = new FlowDirection[InitialCapacity];

    /// <summary>Whether the layout of each Element mirrors what it places.</summary>
    private bool[] _isMirrored = new bool[InitialCapacity];

    /// <summary>Gets the flow direction an Element was given.</summary>
    /// <param name="id">The Element, or <see cref="ElementId.Root"/> for the window.</param>
    /// <returns>The direction.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public FlowDirection Flow(ElementId id) => _flow[Index(id)];

    /// <summary>Gives an Element a flow direction.</summary>
    /// <param name="id">The Element, or <see cref="ElementId.Root"/> for the window.</param>
    /// <param name="direction">The direction.</param>
    /// <returns><see langword="true"/> when a layout must place its children again.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public bool SetFlow(ElementId id, FlowDirection direction)
    {
        var index = Index(id);
        if (_flow[index] == direction)
            return false;

        _flow[index] = direction;
        var isMirrored = direction == FlowDirection.Inherited
            ? index != None && _isMirrored[_parent[index]]
            : direction == FlowDirection.Mirrored;
        if (_isMirrored[index] == isMirrored)
            return false;

        // An Element placed within this one, or below it, is placed from its other edge.
        var reachesLayout = Mirror(index, isMirrored);
        MarkPlacement();
        if (!reachesLayout && !_placementPending)
            return false;

        Record(index, InvalidationReason.FlowDirectionChanged);

        return true;
    }

    /// <summary>Sets whether the flow of an Element and of every Element below that inherits it is mirrored.</summary>
    /// <param name="top">The index of the Element.</param>
    /// <param name="isMirrored">Whether the flow is mirrored.</param>
    /// <returns><see langword="true"/> when one of them has a layout, which is queued to place its children again.</returns>
    private bool Mirror(int top, bool isMirrored)
    {
        var reachesLayout = false;
        var index = top;
        while (true)
        {
            _isMirrored[index] = isMirrored;
            if (_layout[index] is not null)
            {
                _needsArrange[index] = true;
                Enqueue(index);
                reachesLayout = true;
            }

            // The walk follows the links, so it needs no stack, and passes over subtrees with a direction of their own.
            var next = FirstInheriting(_firstChild[index]);
            while (next == None)
            {
                if (index == top)
                    return reachesLayout;

                next = FirstInheriting(_nextSibling[index]);
                if (next == None)
                    index = _parent[index];
            }

            index = next;
        }
    }

    /// <summary>Gets the first Element from a sibling on that inherits its flow direction.</summary>
    /// <param name="index">The index of an Element, or <see cref="None"/>.</param>
    /// <returns>The index, or <see cref="None"/>.</returns>
    private int FirstInheriting(int index)
    {
        while (index != None && _flow[index] != FlowDirection.Inherited)
            index = _nextSibling[index];

        return index;
    }

    /// <summary>Gets the horizontal position of a rectangle a layout placed a child in, from the left of the screen.</summary>
    /// <param name="parent">The index of the parent of the child.</param>
    /// <param name="rectangle">The rectangle, in logical directions.</param>
    /// <returns>The position, from the left edge of the parent.</returns>
    private float HorizontalPosition(int parent, LayoutRect rectangle)
    {
        if (!_isMirrored[parent])
            return rectangle.Start;

        var width = parent == None ? _rootSize.Width : _bounds[parent].Width;

        return width - rectangle.Start - rectangle.Width;
    }

    /// <summary>Forgets the flow direction of an emptied or removed Element, which inherits it again.</summary>
    /// <param name="index">The index of the Element, which is not the root.</param>
    private void ClearFlowDirection(int index)
    {
        _flow[index] = FlowDirection.Inherited;
        _isMirrored[index] = _isMirrored[_parent[index]];
    }

    /// <summary>Grows the columns of flow directions.</summary>
    /// <param name="capacity">The new capacity.</param>
    private void GrowFlowDirections(int capacity)
    {
        Array.Resize(ref _flow, capacity);
        Array.Resize(ref _isMirrored, capacity);
    }
}
