namespace Gooey;

/// <content>
/// Virtualized Elements. Their children are built when a layout reads their index, and a pass that arranged them lets
/// go of the ones it did not read, which stay in the store hidden until another item needs them. The visible range of
/// the nearest scrolling ancestor is what a layout builds children for, so a change of the view arranges them again.
/// </content>
internal sealed partial class ElementStore
{
    /// <summary>The most times one layout pass goes over the virtualized Elements again, because the first round changed what they show.</summary>
    private const int MaxVirtualRounds = 8;

    /// <summary>Where the children of each virtualized Element come from, or <see langword="null"/> for an Element whose children all exist.</summary>
    private IItemSource?[] _source = new IItemSource?[InitialCapacity];

    /// <summary>The visible range each virtualized Element arranged its children for last.</summary>
    private LayoutViewport[] _arrangedView = new LayoutViewport[InitialCapacity];

    /// <summary>The virtualized Elements, in no order.</summary>
    private int[] _virtualHosts = new int[InitialCapacity];

    /// <summary>The place of each virtualized Element on <see cref="_virtualHosts"/>.</summary>
    private int[] _virtualSlot = new int[InitialCapacity];

    /// <summary>The number of virtualized Elements.</summary>
    private int _virtualCount;

    /// <summary>Whether the view of some virtualized Element may have changed since the last pass.</summary>
    private bool _virtualPending;

    /// <summary>The virtualized Element that is building a child, whose own layout the change of its child must not invalidate, or <c>-1</c> when none is. The root is index <c>0</c>, so <see cref="None"/> cannot mean none.</summary>
    private int _realizingHost = -1;

    /// <summary>Whether each Element is hidden: a virtualized child waiting to be reused, which is not laid out and draws nothing.</summary>
    private bool[] _hidden = new bool[InitialCapacity];

    /// <summary>The number of hidden Elements.</summary>
    private int _hiddenCount;

    /// <summary>Gets the number of Quads the last draw list wrote.</summary>
    public int DrawnBoxCount { get; private set; }

    /// <summary>Gets the number of Glyph Runs the last draw list wrote.</summary>
    public int DrawnGlyphRunCount { get; private set; }

    /// <summary>Gets the number of glyphs the last draw list wrote.</summary>
    public int DrawnGlyphCount { get; private set; }

    /// <summary>Makes an Element virtualized: a layout reads its children from a source instead of finding them in the tree.</summary>
    /// <param name="id">The Element, which has no children.</param>
    /// <param name="source">Where the children come from.</param>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public void SetItemSource(ElementId id, IItemSource source)
    {
        var index = Index(id);
        _source[index] = source;
        _arrangedView[index] = new LayoutViewport(float.NegativeInfinity, float.NegativeInfinity);
        _virtualSlot[index] = _virtualCount;
        _virtualHosts[_virtualCount++] = index;
        _virtualPending = true;
    }

    /// <summary>Hides an Element that a virtualized parent keeps for later, or shows it again.</summary>
    /// <param name="id">The Element, a child of a virtualized Element.</param>
    /// <param name="hidden">Whether it is hidden.</param>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public void SetHidden(ElementId id, bool hidden)
    {
        var index = Index(id);
        if (_hidden[index] == hidden)
            return;

        _hidden[index] = hidden;
        _hiddenCount += hidden ? 1 : -1;
        _paintDirty = true;
        if (!hidden)
        {
            MarkSubtreeDamaged(index);

            return;
        }

        // What it covered must be drawn over, and nothing of it is drawn from now on.
        var i = index;
        while (true)
        {
            Damage.Add(_covered[i]);
            _covered[i] = default;
            _damaged[i] = false;
            if (_firstChild[i] != None)
            {
                i = _firstChild[i];
                continue;
            }

            while (i != index && _nextSibling[i] == None)
                i = _parent[i];

            if (i == index)
                return;

            i = _nextSibling[i];
        }
    }

    /// <summary>Gets the child of an item for a layout that reads it, shaping the Texts it has before the layout measures them.</summary>
    /// <param name="source">Where the children come from.</param>
    /// <param name="host">The index of the virtualized Element.</param>
    /// <param name="item">The index of the item.</param>
    /// <returns>The index of the child in the store.</returns>
    internal int RealizeItem(IItemSource source, int host, int item)
    {
        var outer = _realizingHost;
        _realizingHost = host;
        try
        {
            var child = Index(source.Realize(item));
            if (ChangedTextCount > 0)
                ShapeSubtree(child);

            return child;
        }
        finally
        {
            _realizingHost = outer;
        }
    }

    /// <summary>Gets the part of an Element that can be seen.</summary>
    /// <param name="index">The index of the Element, whose ancestors are laid out.</param>
    /// <returns>The view of its nearest scrolling ancestor, or the client area when none scrolls, measured from the top of the Element.</returns>
    internal LayoutViewport ViewportOf(int index)
    {
        var scroller = ScrollingAncestor(index);
        if (scroller == None)
        {
            var (_, top) = ContentPosition(index, None, includeOwnStick: true);

            return new LayoutViewport((float)-top, (float)(_rootSize.Height - top));
        }

        var (_, y) = ContentPosition(index, scroller, includeOwnStick: true);
        var start = -_shiftY[scroller];

        return new LayoutViewport(start - y, start + _bounds[scroller].Height - y);
    }

    /// <summary>Scrolls the nearest scrolling ancestor of an Element.</summary>
    /// <param name="index">The index of the Element.</param>
    /// <param name="delta">The distance down, in physical pixels.</param>
    internal void ScrollAncestorBy(int index, float delta)
    {
        var scroller = ScrollingAncestor(index);
        if (scroller == None || delta == 0f)
            return;

        _scrollRequest[scroller] = new Point(_scrollRequest[scroller].X, -_shiftY[scroller] + delta);
        Record(scroller, InvalidationReason.ScrollOffsetChanged);
        ResolveScroll(scroller);
    }

    /// <summary>Gets the nearest ancestor of an Element that scrolls.</summary>
    /// <param name="index">The index of the Element.</param>
    /// <returns>The index of the ancestor, or <see cref="None"/> when none scrolls.</returns>
    private int ScrollingAncestor(int index)
    {
        var scroller = _parent[index];
        while (scroller != None && _overflow[scroller] != Overflow.Scroll)
            scroller = _parent[scroller];

        return scroller;
    }

    /// <summary>Gets the children of an Element for its layout.</summary>
    /// <param name="index">The index of the Element.</param>
    /// <param name="first">Where its children begin on the child stack.</param>
    /// <param name="count">The number of children on the stack.</param>
    /// <returns>The view of the children, which are those of the source if the Element is virtualized.</returns>
    private LayoutChildren OpenChildren(int index, int first, int count) =>
        _source[index] is { } source ? new LayoutChildren(this, first, source.Count, source, index) : new LayoutChildren(this, first, count);

    /// <summary>Lets a virtualized Element go of the children its layout did not read, and keeps the range it arranged them for.</summary>
    /// <param name="index">The index of the Element.</param>
    private void FinishVirtualArrange(int index)
    {
        if (_source[index] is not { } source)
            return;

        source.EndPass();
        _arrangedView[index] = ViewportOf(index);
    }

    /// <summary>Has the virtualized Elements whose view changed, or whose items made them another size, arrange again.</summary>
    /// <returns><see langword="true"/> when any Element is queued.</returns>
    private bool RefreshVirtualHosts()
    {
        _virtualPending = false;
        var queued = false;
        for (var i = 0; i < _virtualCount; i++)
        {
            var host = _virtualHosts[i];

            // A request for an offset the content could not hold yet is kept, and holds once the content is as large.
            if (ScrollingAncestor(host) is var scroller and not None)
                ResolveScroll(scroller);

            if (_arrangedView[host] != ViewportOf(host))
            {
                Record(host, InvalidationReason.ScrollOffsetChanged);
                _needsArrange[host] = true;
                Enqueue(host);
                queued = true;
            }

            // Items measured while arranging make the list as large as they are, which the layouts above must know.
            if (_measurementCount[host] > 0)
            {
                var constraints = _latestMeasurement[host].Constraints;
                var before = _latestMeasurement[host].Size;
                ForgetMeasurements(host);
                if (Measure(host, constraints) != before)
                {
                    InvalidateSize(host);
                    queued = true;
                }
            }
        }

        return queued || _queuedCount > 0;
    }

    /// <summary>Shapes the Texts of a subtree that must be shaped, which a layout needs before it measures them.</summary>
    /// <param name="top">The index of the top of the subtree.</param>
    private void ShapeSubtree(int top)
    {
        var i = top;
        while (true)
        {
            if (_needsShaping[i])
                Shape(IdOf(i), _shaper);

            if (_firstChild[i] != None)
            {
                i = _firstChild[i];
                continue;
            }

            while (i != top && _nextSibling[i] == None)
                i = _parent[i];

            if (i == top)
                return;

            i = _nextSibling[i];
        }
    }

    /// <summary>Takes an Element off the lists of virtualized and hidden Elements, as it is removed.</summary>
    /// <param name="index">The index of the Element.</param>
    private void ClearVirtual(int index)
    {
        if (_source[index] is not null)
        {
            var last = _virtualHosts[--_virtualCount];
            _virtualHosts[_virtualSlot[index]] = last;
            _virtualSlot[last] = _virtualSlot[index];
            _source[index] = null;
        }

        if (_hidden[index])
            _hiddenCount--;

        _hidden[index] = false;
    }

    /// <summary>Grows the columns of virtualization.</summary>
    /// <param name="capacity">The new capacity.</param>
    private void GrowVirtualization(int capacity)
    {
        Array.Resize(ref _source, capacity);
        Array.Resize(ref _arrangedView, capacity);
        Array.Resize(ref _virtualHosts, capacity);
        Array.Resize(ref _virtualSlot, capacity);
        Array.Resize(ref _hidden, capacity);
    }
}
