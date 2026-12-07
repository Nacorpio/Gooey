namespace Gooey;

/// <content>
/// Positioning and stacking order. A relative Element is shifted where it is placed. An absolute or fixed Element is left
/// out of the children of its parent's layout, and placed after layout by a pass of its own, which runs only when
/// something it depends on may have changed. Elements that are positioned or have a z-index are drawn in the order of CSS
/// stacking contexts, which the store works out when it changes and keeps until then.
/// </content>
internal sealed partial class ElementStore
{
    /// <summary>The positioning of each Element.</summary>
    private Positioning[] _positioning = new Positioning[InitialCapacity];

    /// <summary>The offsets of each Element.</summary>
    private PositionOffsets[] _offsets = new PositionOffsets[InitialCapacity];

    /// <summary>The z-index of each Element that has one.</summary>
    private int[] _zIndex = new int[InitialCapacity];

    /// <summary>Whether each Element has a z-index.</summary>
    private bool[] _hasZIndex = new bool[InitialCapacity];

    /// <summary>The Elements that are absolute or fixed, in no order.</summary>
    private int[] _outOfFlow = new int[InitialCapacity];

    /// <summary>The place of each absolute or fixed Element on <see cref="_outOfFlow"/>.</summary>
    private int[] _outOfFlowSlot = new int[InitialCapacity];

    /// <summary>The number of Elements on <see cref="_outOfFlow"/>.</summary>
    private int _outOfFlowCount;

    /// <summary>Whether absolute and fixed Elements must be placed again.</summary>
    private bool _placementPending;

    /// <summary>The pass that last placed each Element.</summary>
    private int[] _placedStamp = new int[InitialCapacity];

    /// <summary>The number of the placement pass that runs or ran last.</summary>
    private int _stamp;

    /// <summary>The number of Elements that are positioned or have a z-index, which is how many make the draw order differ from tree order.</summary>
    private int _orderedCount;

    /// <summary>Whether the draw order must be worked out again.</summary>
    private bool _paintDirty = true;

    /// <summary>The Elements in the order they are drawn, back to front, while <see cref="_orderedCount"/> is not zero.</summary>
    private int[] _paintOrder = new int[InitialCapacity];

    /// <summary>The number of Elements on <see cref="_paintOrder"/>.</summary>
    private int _paintCount;

    /// <summary>The z-indexes and tree order of the stacking contexts that are being sorted, one segment for each context that is being drawn.</summary>
    private long[] _sortKeys = new long[InitialCapacity];

    /// <summary>The Element of each entry of <see cref="_sortKeys"/>.</summary>
    private int[] _sortElements = new int[InitialCapacity];

    /// <summary>The number of entries of <see cref="_sortKeys"/> in use.</summary>
    private int _sortTop;

    /// <summary>Gets the positioning of an Element.</summary>
    /// <param name="id">The Element.</param>
    /// <returns>The positioning.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public Positioning GetPositioning(ElementId id) => _positioning[Index(id)];

    /// <summary>Gets the offsets of an Element.</summary>
    /// <param name="id">The Element.</param>
    /// <returns>The offsets.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public PositionOffsets GetOffsets(ElementId id) => _offsets[Index(id)];

    /// <summary>Gets the z-index of an Element.</summary>
    /// <param name="id">The Element.</param>
    /// <returns>The z-index, or <see langword="null"/> for none.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public int? GetZIndex(ElementId id)
    {
        var index = Index(id);

        return _hasZIndex[index] ? _zIndex[index] : null;
    }

    /// <summary>Changes how an Element is positioned.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="positioning">The positioning.</param>
    /// <returns><see langword="true"/> when it is another than before.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public bool SetPositioning(ElementId id, Positioning positioning)
    {
        var index = Index(id);
        var old = _positioning[index];
        if (old == positioning)
            return false;

        var parent = _parent[index];
        var wasOutOfFlow = IsOutOfFlow(index);

        // The shift of the old positioning goes, and that of the new one is added, so the bounds are those of a static Element in between.
        var (oldX, oldY) = RelativeShift(index);
        _positioning[index] = positioning;
        if (old == Positioning.Sticky)
        {
            _stickX[index] = 0f;
            _stickY[index] = 0f;
        }

        var (newX, newY) = RelativeShift(index);
        _orderedCount += (positioning == Positioning.Static ? 0 : 1) - (old == Positioning.Static ? 0 : 1);
        Record(index, InvalidationReason.PositioningChanged);

        if (IsOutOfFlow(index) != wasOutOfFlow)
        {
            if (wasOutOfFlow)
                RemoveOutOfFlow(index);
            else
                AddOutOfFlow(index);

            // The layout of the parent gains or loses a child.
            if (_layout[parent] is not null)
            {
                Record(parent, InvalidationReason.LayoutChildrenChanged);
                InvalidateContent(parent);
            }
            else if (wasOutOfFlow)
            {
                _bounds[index] = Shifted(index, AsGiven(index));
            }

            if (_layout[index] is not null)
                InvalidateContent(index);
        }
        else if (!IsOutOfFlow(index))
        {
            _bounds[index] = _bounds[index] with { X = _bounds[index].X - oldX + newX, Y = _bounds[index].Y - oldY + newY };
        }

        ChangeOrder(index);

        return true;
    }

    /// <summary>Changes the offsets of an Element.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="offsets">The offsets.</param>
    /// <returns><see langword="true"/> when they are others than before.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public bool SetOffsets(ElementId id, PositionOffsets offsets)
    {
        var index = Index(id);
        if (_offsets[index] == offsets)
            return false;

        var (oldX, oldY) = RelativeShift(index);
        _offsets[index] = offsets;
        Record(index, InvalidationReason.PositioningChanged);
        if (_positioning[index] == Positioning.Relative)
        {
            var (newX, newY) = RelativeShift(index);
            _bounds[index] = _bounds[index] with { X = _bounds[index].X - oldX + newX, Y = _bounds[index].Y - oldY + newY };
            _damaged[index] = true;
        }
        else if (IsOutOfFlow(index))
        {
            MarkPlacement();
        }

        return _positioning[index] != Positioning.Static;
    }

    /// <summary>Changes the z-index of an Element.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="zIndex">The z-index, or <see langword="null"/> for none.</param>
    /// <returns><see langword="true"/> when it is another than before.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public bool SetZIndex(ElementId id, int? zIndex)
    {
        var index = Index(id);
        if (GetZIndex(id) == zIndex)
            return false;

        _orderedCount += (zIndex.HasValue ? 1 : 0) - (_hasZIndex[index] ? 1 : 0);
        _hasZIndex[index] = zIndex.HasValue;
        _zIndex[index] = zIndex.GetValueOrDefault();
        Record(index, InvalidationReason.StackingOrderChanged);
        ChangeOrder(index);

        return true;
    }

    /// <summary>Gets whether an Element takes no room in the layout of its parent.</summary>
    /// <param name="index">The index of an Element.</param>
    /// <returns><see langword="true"/> when it is absolute or fixed.</returns>
    private bool IsOutOfFlow(int index) => _positioning[index] is Positioning.Absolute or Positioning.Fixed;

    /// <summary>Has the next frame draw an Element and what is below it again, and the draw order worked out again.</summary>
    /// <param name="index">The index of the Element.</param>
    private void ChangeOrder(int index)
    {
        _paintDirty = true;
        MarkSubtreeDamaged(index);
    }

    /// <summary>Has absolute and fixed Elements placed again before the next frame.</summary>
    private void MarkPlacement()
    {
        if (_outOfFlowCount > 0)
            _placementPending = true;
    }

    /// <summary>Gets how far a relative Element is moved from where it is placed.</summary>
    /// <param name="index">The index of an Element.</param>
    /// <returns>The distances along x and y, which are <c>0</c> for an Element that is not relative.</returns>
    private (float X, float Y) RelativeShift(int index)
    {
        if (_positioning[index] != Positioning.Relative)
            return default;

        var offsets = _offsets[index];
        var x = offsets.Start ?? -offsets.End ?? 0f;
        var y = offsets.Top ?? -offsets.Bottom ?? 0f;

        // Only what a layout places is mirrored.
        var parent = _parent[index];

        return _layout[parent] is not null && _isMirrored[parent] ? (-x, y) : (x, y);
    }

    /// <summary>Moves a rectangle by the shift of a relative Element.</summary>
    /// <param name="index">The index of an Element.</param>
    /// <param name="rectangle">The rectangle where it is placed.</param>
    /// <returns>The rectangle where it is.</returns>
    private Rect Shifted(int index, Rect rectangle)
    {
        var (x, y) = RelativeShift(index);

        return rectangle with { X = rectangle.X + x, Y = rectangle.Y + y };
    }

    /// <summary>Puts an Element on the list of those that are out of flow.</summary>
    /// <param name="index">The index of the Element.</param>
    private void AddOutOfFlow(int index)
    {
        _outOfFlowSlot[index] = _outOfFlowCount;
        _outOfFlow[_outOfFlowCount++] = index;
        _placementPending = true;
    }

    /// <summary>Takes an Element off the list of those that are out of flow.</summary>
    /// <param name="index">The index of the Element.</param>
    private void RemoveOutOfFlow(int index)
    {
        var last = _outOfFlow[--_outOfFlowCount];
        _outOfFlow[_outOfFlowSlot[index]] = last;
        _outOfFlowSlot[last] = _outOfFlowSlot[index];
    }

    /// <summary>Places every absolute and fixed Element.</summary>
    private void PlaceOutOfFlow()
    {
        _placementPending = false;
        _stamp++;
        for (var i = 0; i < _outOfFlowCount; i++)
            PlaceOne(_outOfFlow[i]);
    }

    /// <summary>Places an absolute or fixed Element within its reference, and arranges what it holds.</summary>
    /// <param name="index">The index of the Element.</param>
    private void PlaceOne(int index)
    {
        if (_placedStamp[index] == _stamp)
            return;

        _placedStamp[index] = _stamp;

        // One that is out of flow above this Element goes first, as it may move or resize the reference.
        for (var above = _parent[index]; above != None; above = _parent[above])
        {
            if (IsOutOfFlow(above))
            {
                PlaceOne(above);
                break;
            }
        }

        var parent = _parent[index];
        var reference = _positioning[index] == Positioning.Fixed ? None : ReferenceOf(index);
        var room = reference == None ? _rootSize : new LayoutSize(_bounds[reference].Width, _bounds[reference].Height);
        var offsets = _offsets[index];
        var own = OwnSize(index);
        var availableWidth = Math.Max(0f, room.Width - (offsets.Start ?? 0f) - (offsets.End ?? 0f));
        var availableHeight = Math.Max(0f, room.Height - (offsets.Top ?? 0f) - (offsets.Bottom ?? 0f));

        var width = own.Width > 0f ? own.Width
            : offsets.Start.HasValue && offsets.End.HasValue ? availableWidth
            : Measure(index, new LayoutConstraints(0f, availableWidth, 0f, availableHeight)).Width;
        var height = own.Height > 0f ? own.Height
            : offsets.Top.HasValue && offsets.Bottom.HasValue ? availableHeight
            : Measure(index, new LayoutConstraints(width, width, 0f, availableHeight)).Height;

        // Where the parent is within the reference, so what is placed from the reference can be placed from the parent.
        var (parentX, parentY) = (0f, 0f);
        for (var above = parent; above != reference; above = _parent[above])
        {
            parentX += _bounds[above].X;
            parentY += _bounds[above].Y;
        }

        var given = _given[index];
        float x;
        if (offsets.Start.HasValue || offsets.End.HasValue)
        {
            var start = offsets.Start ?? room.Width - offsets.End!.Value - width;
            x = (_isMirrored[reference] ? room.Width - start - width : start) - parentX;
        }
        else
        {
            x = given.X - (reference == None && _positioning[index] == Positioning.Fixed ? parentX : 0f);
        }

        float y;
        if (offsets.Top.HasValue || offsets.Bottom.HasValue)
            y = (offsets.Top ?? room.Height - offsets.Bottom!.Value - height) - parentY;
        else
            y = given.Y - (_positioning[index] == Positioning.Fixed ? parentY : 0f);

        var rectangle = new Rect(x, y, width, height);
        if (!_bounds[index].Equals(rectangle))
            _bounds[index] = rectangle;

        ArrangeChildren(index, new LayoutSize(width, height));
    }

    /// <summary>Gets the Element an absolute Element is placed within.</summary>
    /// <param name="index">The index of the Element.</param>
    /// <returns>The index of its nearest ancestor that is positioned, or <see cref="None"/> for the window.</returns>
    private int ReferenceOf(int index)
    {
        var above = _parent[index];
        while (above != None && _positioning[above] == Positioning.Static)
            above = _parent[above];

        return above;
    }

    /// <summary>Forgets the positioning and z-index of a removed or emptied Element.</summary>
    /// <param name="index">The index of the Element.</param>
    private void ClearPositioning(int index)
    {
        if (IsOutOfFlow(index))
            RemoveOutOfFlow(index);

        _orderedCount -= (_positioning[index] == Positioning.Static ? 0 : 1) + (_hasZIndex[index] ? 1 : 0);
        _positioning[index] = Positioning.Static;
        _offsets[index] = default;
        _hasZIndex[index] = false;
        _zIndex[index] = 0;
        _stickX[index] = 0f;
        _stickY[index] = 0f;
        _paintDirty = true;
    }

    /// <summary>Grows the columns of positioning, and the room the draw order is worked out in.</summary>
    /// <param name="capacity">The new capacity.</param>
    private void GrowPositioning(int capacity)
    {
        Array.Resize(ref _positioning, capacity);
        Array.Resize(ref _offsets, capacity);
        Array.Resize(ref _zIndex, capacity);
        Array.Resize(ref _hasZIndex, capacity);
        Array.Resize(ref _outOfFlow, capacity);
        Array.Resize(ref _outOfFlowSlot, capacity);
        Array.Resize(ref _placedStamp, capacity);
        Array.Resize(ref _paintOrder, capacity);
        Array.Resize(ref _sortKeys, capacity);
        Array.Resize(ref _sortElements, capacity);
        _paintDirty = true;
    }

    /// <summary>Works out the order the Elements are drawn in, as the stacking contexts of CSS give it.</summary>
    private void BuildPaintOrder()
    {
        _paintCount = 0;
        _sortTop = 0;
        EmitContext(None);
        _paintDirty = false;
    }

    /// <summary>Gets whether an Element starts a stacking context: it has a z-index, and is positioned or is placed by a layout.</summary>
    /// <param name="index">The index of an Element.</param>
    /// <returns><see langword="true"/> when its subtree is drawn as one layer.</returns>
    private bool IsContext(int index) => _hasZIndex[index] && (_positioning[index] != Positioning.Static || _layout[_parent[index]] is not null);

    /// <summary>Draws the Elements of a stacking context, in the order the CSS painting order gives.</summary>
    /// <param name="root">The index of the Element that starts the context, drawn first, or <see cref="None"/> for the window.</param>
    private void EmitContext(int root)
    {
        if (root != None)
            _paintOrder[_paintCount++] = root;

        EmitLayers(root, negative: true);
        EmitFlow(root);

        // Positioned Elements without a z-index, and contexts at zero, follow each other in tree order.
        for (var e = FirstVisibleChild(root); e != None;)
        {
            if (IsContext(e))
            {
                if (_zIndex[e] == 0)
                    EmitContext(e);

                e = After(e, root, descend: false);
            }
            else
            {
                if (_positioning[e] != Positioning.Static)
                {
                    _paintOrder[_paintCount++] = e;
                    EmitFlow(e);
                }

                e = After(e, root, descend: true);
            }
        }

        EmitLayers(root, negative: false);
    }

    /// <summary>Draws the Elements of a context that are not positioned and start no context, in tree order, with what they hold.</summary>
    /// <param name="root">The index of the Element whose subtree is walked, which is not drawn.</param>
    private void EmitFlow(int root)
    {
        for (var e = FirstVisibleChild(root); e != None;)
        {
            if (IsContext(e) || _positioning[e] != Positioning.Static)
            {
                e = After(e, root, descend: false);
                continue;
            }

            _paintOrder[_paintCount++] = e;
            e = After(e, root, descend: true);
        }
    }

    /// <summary>Draws the stacking contexts of one context that have a z-index below zero, or above it, from the lowest.</summary>
    /// <param name="root">The index of the Element that starts the context.</param>
    /// <param name="negative">Whether to draw those below zero, which go behind the flow, or those above, which go in front of it.</param>
    private void EmitLayers(int root, bool negative)
    {
        var first = _sortTop;
        for (var e = FirstVisibleChild(root); e != None;)
        {
            if (IsContext(e))
            {
                var z = _zIndex[e];
                if (negative ? z < 0 : z > 0)
                {
                    // The tree order breaks ties, as it does in CSS.
                    _sortKeys[_sortTop] = ((long)z - int.MinValue << 32) | (uint)(_sortTop - first);
                    _sortElements[_sortTop++] = e;
                }

                e = After(e, root, descend: false);
            }
            else
            {
                e = After(e, root, descend: true);
            }
        }

        var last = _sortTop;
        _sortKeys.AsSpan(first, last - first).Sort();
        for (var i = first; i < last; i++)
            EmitContext(_sortElements[first + (int)(_sortKeys[i] & uint.MaxValue)]);

        _sortTop = first;
    }

    /// <summary>Gets the Element that follows another in the subtree of a root, in tree order.</summary>
    /// <param name="index">The index of an Element below the root.</param>
    /// <param name="root">The index of the Element whose subtree is walked.</param>
    /// <param name="descend">Whether to enter the Element's own children.</param>
    /// <returns>The index, or <see cref="None"/> after the last.</returns>
    private int After(int index, int root, bool descend)
    {
        var next = descend && _firstChild[index] != None ? _firstChild[index] : AfterWithin(index, root);

        // A hidden Element is never reached, so neither is anything below it.
        while (_hiddenCount > 0 && next != None && _hidden[next])
            next = AfterWithin(next, root);

        return next;
    }

    /// <summary>Gets the Element that follows a subtree, within the subtree of a root.</summary>
    /// <param name="index">The index of the top of the subtree.</param>
    /// <param name="root">The index of the Element whose subtree is walked.</param>
    /// <returns>The index, or <see cref="None"/> after the last.</returns>
    private int AfterWithin(int index, int root)
    {
        while (index != root && _nextSibling[index] == None)
            index = _parent[index];

        return index == root ? None : _nextSibling[index];
    }

    /// <summary>Gets the first child of an Element that is not hidden.</summary>
    /// <param name="root">The index of the Element.</param>
    /// <returns>The index, or <see cref="None"/> when it has none.</returns>
    private int FirstVisibleChild(int root)
    {
        var child = _firstChild[root];
        while (_hiddenCount > 0 && child != None && _hidden[child])
            child = _nextSibling[child];

        return child;
    }
}
