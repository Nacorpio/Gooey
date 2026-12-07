namespace Gooey;

/// <content>
/// Layout. The bounds column holds where each Element is, and the given column what the app asked for, which differ only
/// where a layout decides. A change invalidates the layout of its parent and of every ancestor whose size can depend on
/// it, and queues the highest of them. A pass then arranges the queued Elements, and goes below them only where an
/// Element changed or got another size.
/// </content>
internal sealed partial class ElementStore
{
    /// <summary>The layout of each Element.</summary>
    private ILayout?[] _layout = new ILayout?[InitialCapacity];

    /// <summary>The number of Elements with a layout, the root included.</summary>
    private int _layoutCount;

    /// <summary>The rectangle the app gave each Element, whose size is <c>0</c> on an axis where it gave none.</summary>
    private Rect[] _given = new Rect[InitialCapacity];

    /// <summary>The size of the content of each Text when no width breaks it.</summary>
    private LayoutSize[] _line = new LayoutSize[InitialCapacity];

    /// <summary>The answer to the latest question about the size of each Element.</summary>
    private Measurement[] _latestMeasurement = new Measurement[InitialCapacity];

    /// <summary>The answer before the latest, so a layout that asks each child two questions finds both again.</summary>
    private Measurement[] _earlierMeasurement = new Measurement[InitialCapacity];

    /// <summary>The number of kept answers of each Element that still hold, from the latest.</summary>
    private byte[] _measurementCount = new byte[InitialCapacity];

    /// <summary>Whether the children of each Element with a layout must be arranged again whatever its size.</summary>
    private bool[] _needsArrange = new bool[InitialCapacity];

    /// <summary>The size each Element with a layout last arranged its children in.</summary>
    private LayoutSize[] _arrangedSize = new LayoutSize[InitialCapacity];

    /// <summary>The Elements where the next layout pass starts.</summary>
    private int[] _layoutQueue = new int[InitialCapacity];

    /// <summary>Whether each index is on the layout queue, which holds it once however often it is invalidated.</summary>
    private bool[] _isQueued = new bool[InitialCapacity];

    /// <summary>The number of indices on the layout queue.</summary>
    private int _queuedCount;

    /// <summary>The indices of the children of the layouts that are running, those of a parent below those of its children.</summary>
    private int[] _childStack = new int[InitialCapacity];

    /// <summary>The number of indices on the child stack.</summary>
    private int _childStackCount;

    /// <summary>The size of the window, which is the size of the root.</summary>
    private LayoutSize _rootSize;

    /// <summary>The shaper of the layout pass that is running or ran last.</summary>
    private TextShaper _shaper = null!;

    /// <summary>Gets the ID of the window, for the Invalidation Causes. The default is <c>0</c>.</summary>
    public long WindowId { get; init; }

    /// <summary>Gets whether a layout may place an Element somewhere else than where the store has it now.</summary>
    public bool IsLayoutPending => (_layoutCount > 0 && (_queuedCount > 0 || ChangedTextCount > 0)) || _placementPending || (_virtualCount > 0 && _virtualPending);

    /// <summary>Gets the layout of an Element.</summary>
    /// <param name="id">The Element, or <see cref="ElementId.Root"/> for the window.</param>
    /// <returns>The layout, or <see langword="null"/> when its children stay where they were put.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public ILayout? Layout(ElementId id) => _layout[Index(id)];

    /// <summary>Changes the layout of an Element.</summary>
    /// <param name="id">The Element, or <see cref="ElementId.Root"/> for the window.</param>
    /// <param name="layout">The layout, or <see langword="null"/> to put the children back where they were given.</param>
    /// <returns><see langword="true"/> when the layout is another than before.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public bool SetLayout(ElementId id, ILayout? layout)
    {
        var index = Index(id);
        var old = _layout[index];
        if (Equals(old, layout))
            return false;

        _layout[index] = layout;
        _layoutCount += (layout is null ? 0 : 1) - (old is null ? 0 : 1);
        Record(index, InvalidationReason.LayoutChanged);
        if (layout is not null)
        {
            InvalidateContent(index);
            return true;
        }

        for (var child = _firstChild[index]; child != None; child = _nextSibling[child])
        {
            if (!IsOutOfFlow(child))
                _bounds[child] = Shifted(child, AsGiven(child));

            if (_layout[child] is not null)
                InvalidateContent(child);
        }

        // Without its layout the Element no longer takes a size from its content.
        if (index != None)
        {
            if (_layout[_parent[index]] is null && !IsOutOfFlow(index))
                _bounds[index] = Shifted(index, AsGiven(index));

            InvalidateSize(index);
        }

        // Elements with a z-index start a context only where a layout places them.
        if (_orderedCount > 0)
            ChangeOrder(index);

        MarkPlacement();

        return true;
    }

    /// <summary>Has the layout of an Element asked again.</summary>
    /// <param name="id">The Element, or <see cref="ElementId.Root"/> for the window.</param>
    /// <returns><see langword="true"/> when the Element has a layout.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public bool InvalidateLayout(ElementId id)
    {
        var index = Index(id);
        if (_layout[index] is null)
            return false;

        Record(index, InvalidationReason.LayoutChanged);
        InvalidateContent(index);

        return true;
    }

    /// <summary>Gets the rectangle the app gave an Element.</summary>
    /// <param name="id">The Element.</param>
    /// <returns>The rectangle.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public Rect Given(ElementId id) => _given[Index(id)];

    /// <summary>Changes the rectangle the app gives an Element, which places it at once unless a layout does.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="given">The rectangle.</param>
    /// <returns><see langword="true"/> when the rectangle is another than before.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public bool SetGiven(ElementId id, Rect given)
    {
        var index = Index(id);
        var old = _given[index];
        if (old.Equals(given))
            return false;

        _given[index] = given;
        MarkPlacement();
        if (_layout[_parent[index]] is null && !IsOutOfFlow(index))
        {
            ref var bounds = ref _bounds[index];

            // A Text is as large as its lines, and a size taken from content stays until layout measures it again.
            var keepsWidth = _kind[index] == ElementKind.Text || (given.Width == 0f && _layout[index] is not null);
            var keepsHeight = _kind[index] == ElementKind.Text || (given.Height == 0f && _layout[index] is not null);
            bounds = Shifted(index, new Rect(given.X, given.Y, keepsWidth ? bounds.Width : given.Width, keepsHeight ? bounds.Height : given.Height));
            _damaged[index] = true;
        }

        if (old.Width != given.Width || old.Height != given.Height)
            InvalidateSize(index);

        return true;
    }

    /// <summary>Gives the root the size of the window.</summary>
    /// <param name="size">The client size of the window.</param>
    public void ResizeRoot(PixelSize size)
    {
        _rootSize = new LayoutSize(size.Width, size.Height);
        MarkPlacement();
        if (_layout[None] is null)
            return;

        Record(None, InvalidationReason.LayoutSizeChanged);
        InvalidateContent(None);
    }

    /// <summary>Arranges every Element whose layout was invalidated. Every Text must be shaped.</summary>
    /// <param name="shaper">The shaper, which a layout that measures a Text may need.</param>
    public void LayOut(TextShaper shaper)
    {
        _shaper = shaper;

        // What a pass moves or resizes may be what an absolute Element is placed within.
        if (_queuedCount > 0)
            MarkPlacement();

        // A virtualized Element builds what its view shows, which may make it another size or move its view, so they go over again.
        for (var round = 0; ; round++)
        {
            while (_queuedCount > 0)
            {
                var index = _layoutQueue[_queuedCount - 1];
                if (!IsPending(index))
                {
                    Dequeue();
                    continue;
                }

                // An ancestor goes first, as it may give the Element another size.
                var highest = index;
                for (var i = index; i != None;)
                {
                    i = _parent[i];
                    if (IsPending(i))
                        highest = i;
                }

                if (highest == index)
                    Dequeue();

                LayOutFrom(highest);
            }

            if (_virtualCount == 0 || round >= MaxVirtualRounds || !RefreshVirtualHosts())
                break;
        }

        _virtualPending = false;

        if (_placementPending)
            PlaceOutOfFlow();
    }

    /// <summary>Gets the index of a child on the child stack.</summary>
    /// <param name="position">The position on the stack.</param>
    /// <returns>The index of the Element.</returns>
    internal int StackedChild(int position) => _childStack[position];

    /// <summary>Gets the ID of the Element at an index.</summary>
    /// <param name="index">The index of an Element.</param>
    /// <returns>The ID.</returns>
    internal ElementId IdOf(int index) => new(index, _generation[index]);

    /// <summary>Gets the size the app gave an Element.</summary>
    /// <param name="index">The index of an Element.</param>
    /// <returns>The size, <c>0</c> on an axis where the app gave none.</returns>
    internal LayoutSize OwnSize(int index) => new(_given[index].Width, _given[index].Height);

    /// <summary>Gets the size an Element wants, from a kept answer if the question was asked before and nothing changed.</summary>
    /// <param name="index">The index of an Element.</param>
    /// <param name="constraints">The constraints.</param>
    /// <returns>The size.</returns>
    /// <exception cref="ArgumentException"><paramref name="constraints"/> allow no size.</exception>
    /// <exception cref="InvalidOperationException">A layout measured an infinite or undefined size.</exception>
    internal LayoutSize Measure(int index, LayoutConstraints constraints)
    {
        var count = _measurementCount[index];
        if (count > 0 && _latestMeasurement[index].Constraints == constraints)
            return _latestMeasurement[index].Size;

        if (count > 1 && _earlierMeasurement[index].Constraints == constraints)
            return _earlierMeasurement[index].Size;

        Verify(constraints);
        var size = Compute(index, constraints);

        _earlierMeasurement[index] = _latestMeasurement[index];
        _latestMeasurement[index] = new Measurement(constraints, size);
        _measurementCount[index] = (byte)Math.Min(count + 1, 2);

        return size;
    }

    /// <summary>Places an Element where the layout of its parent puts it, and arranges its children if that is needed.</summary>
    /// <param name="index">The index of a child of an Element whose layout is running.</param>
    /// <param name="rectangle">The rectangle, from the parent.</param>
    /// <exception cref="ArgumentException">A value of <paramref name="rectangle"/> is infinite or undefined, or a size is negative.</exception>
    internal void Arrange(int index, LayoutRect rectangle)
    {
        if (!float.IsFinite(rectangle.Start) || !float.IsFinite(rectangle.Top) || !IsExtent(rectangle.Width) || !IsExtent(rectangle.Height))
            throw new ArgumentException($"A layout cannot place an Element at {rectangle}.", nameof(rectangle));

        // The one place where the start of a line becomes a side of the screen.
        _bounds[index] = Shifted(index, new Rect(HorizontalPosition(_parent[index], rectangle), rectangle.Top, rectangle.Width, rectangle.Height));
        ArrangeChildren(index, rectangle.Size);
    }

    /// <summary>Invalidates what depends on the children of an Element, after one was added, removed or moved.</summary>
    /// <param name="index">The index of the parent.</param>
    private void InvalidateChildren(int index)
    {
        if (_layout[index] is null)
            return;

        Record(index, InvalidationReason.LayoutChildrenChanged);
        InvalidateContent(index);
    }

    /// <summary>Invalidates what depends on the size an Element wants, after its given size, its line or its picture changed.</summary>
    /// <param name="index">The index of an Element, which is not the root.</param>
    private void InvalidateSize(int index)
    {
        ForgetMeasurements(index);

        // An Element that takes no room is no business of its parent's layout, only of the one that places it.
        if (IsOutOfFlow(index))
        {
            Record(index, InvalidationReason.LayoutSizeChanged);
            _needsArrange[index] = _layout[index] is not null;
            MarkPlacement();
            return;
        }

        var parent = _parent[index];
        if (_layout[parent] is not null)
        {
            Record(index, InvalidationReason.LayoutSizeChanged);
            InvalidateContent(parent);
        }
        else if (_layout[index] is not null)
        {
            Record(index, InvalidationReason.LayoutSizeChanged);
            _needsArrange[index] = true;
            Enqueue(index);
        }
    }

    /// <summary>
    /// Invalidates the layout of an Element and of each ancestor with a layout whose size can depend on it, and queues
    /// the highest of them.
    /// </summary>
    /// <param name="index">The index of an Element with a layout.</param>
    private void InvalidateContent(int index)
    {
        while (true)
        {
            // The virtualized Element that is building a child arranges its children itself, and its size does not depend on them.
            if (index == _realizingHost)
                return;

            // A layout above that asked for the smallest size of the content depends on it even where the size is given.
            var isFixed = HasSizeWhateverItHolds(index) && !HasMinimum(index);
            ForgetMeasurements(index);
            _needsArrange[index] = true;
            if (IsOutOfFlow(index))
            {
                // It takes no room, so nothing above it depends on it, and the placement pass arranges it.
                MarkPlacement();
                return;
            }

            if (index == None || isFixed || _layout[_parent[index]] is null)
                break;

            index = _parent[index];
        }

        Enqueue(index);
    }

    /// <summary>Gets whether the size an Element wants is the same whatever its children are: it has a size of its own on both axes, or is a Text.</summary>
    /// <param name="index">The index of an Element.</param>
    /// <returns><see langword="true"/> when nothing above it need be laid out for a change below it.</returns>
    private bool HasSizeWhateverItHolds(int index) => _kind[index] == ElementKind.Text || (_given[index].Width > 0f && _given[index].Height > 0f);

    /// <summary>Puts an index on the layout queue, unless it is there.</summary>
    /// <param name="index">The index.</param>
    private void Enqueue(int index)
    {
        if (_isQueued[index])
            return;

        _isQueued[index] = true;
        _layoutQueue[_queuedCount++] = index;
    }

    /// <summary>Takes the last index off the layout queue.</summary>
    private void Dequeue() => _isQueued[_layoutQueue[--_queuedCount]] = false;

    /// <summary>Gets whether a queued Element still waits for the layout pass.</summary>
    /// <param name="index">The index.</param>
    /// <returns><see langword="true"/> when it is queued, has a layout and was not arranged since.</returns>
    private bool IsPending(int index) => _isQueued[index] && _layout[index] is not null && _needsArrange[index];

    /// <summary>Arranges a queued Element, deciding its size first.</summary>
    /// <param name="index">The index of an Element with a layout.</param>
    private void LayOutFrom(int index)
    {
        if (index == None)
        {
            ArrangeChildren(None, _rootSize);
            return;
        }

        // The placement pass gives an Element that takes no room its size, and arranges it.
        if (IsOutOfFlow(index))
        {
            MarkPlacement();
            return;
        }

        var bounds = _bounds[index];

        // Under a layout only an Element whose size does not depend on what changed is queued, so it keeps the size it was given.
        if (_layout[_parent[index]] is not null || _kind[index] == ElementKind.Text)
        {
            ArrangeChildren(index, new LayoutSize(bounds.Width, bounds.Height));
            return;
        }

        var own = OwnSize(index);
        var size = Measure(index, new LayoutConstraints(
            own.Width,
            own.Width > 0f ? own.Width : float.PositiveInfinity,
            own.Height,
            own.Height > 0f ? own.Height : float.PositiveInfinity));
        _bounds[index] = bounds with { Width = size.Width, Height = size.Height };
        ArrangeChildren(index, size);
    }

    /// <summary>Has the layout of an Element arrange its children, unless nothing changed since it did so in the same size.</summary>
    /// <param name="index">The index of an Element.</param>
    /// <param name="size">The size of the Element.</param>
    private void ArrangeChildren(int index, LayoutSize size)
    {
        if (_layout[index] is not { } layout || (!_needsArrange[index] && _arrangedSize[index] == size))
            return;

        var first = PushChildren(index, out var count);
        try
        {
            layout.Arrange(OpenChildren(index, first, count), size);
            FinishVirtualArrange(index);
        }
        finally
        {
            _childStackCount = first;
        }

        _needsArrange[index] = false;
        _arrangedSize[index] = size;
    }

    /// <summary>Works out the size an Element wants.</summary>
    /// <param name="index">The index of an Element.</param>
    /// <param name="constraints">The constraints.</param>
    /// <returns>The size, within the constraints.</returns>
    /// <exception cref="InvalidOperationException">The layout measured an infinite or undefined size.</exception>
    private LayoutSize Compute(int index, LayoutConstraints constraints)
    {
        if (_kind[index] == ElementKind.Text)
        {
            var wanted = _line[index];
            if (_wrapping[index] == TextWrapping.Wrap && constraints.MaxWidth < wanted.Width)
            {
                _shaped[index].WasAskedNarrow = true;
                wanted = _shaped[index].Wrap(_shaper, constraints.MaxWidth);
            }

            // Whole pixels keep what follows a Text on the pixel grid, so its edges stay sharp.
            return constraints.Constrain(new LayoutSize(MathF.Ceiling(wanted.Width), MathF.Ceiling(wanted.Height)));
        }

        var own = OwnSize(index);
        if (own.Width > 0f)
        {
            var width = Math.Clamp(own.Width, constraints.MinWidth, constraints.MaxWidth);
            constraints = constraints with { MinWidth = width, MaxWidth = width };
        }

        if (own.Height > 0f)
        {
            var height = Math.Clamp(own.Height, constraints.MinHeight, constraints.MaxHeight);
            constraints = constraints with { MinHeight = height, MaxHeight = height };
        }

        if (constraints.MinWidth == constraints.MaxWidth && constraints.MinHeight == constraints.MaxHeight)
            return new LayoutSize(constraints.MinWidth, constraints.MinHeight);

        if (_layout[index] is not { } layout)
            return constraints.Constrain(_kind[index] == ElementKind.Image ? PictureSize(index) : default);

        var first = PushChildren(index, out var count);
        LayoutSize size;
        try
        {
            size = constraints.Constrain(layout.Measure(OpenChildren(index, first, count), constraints));
        }
        finally
        {
            _childStackCount = first;
        }

        if (!float.IsFinite(size.Width) || !float.IsFinite(size.Height))
            throw new InvalidOperationException($"The layout {layout.GetType().Name} measured a size of {size}, which is not finite.");

        return size;
    }

    /// <summary>Drops what was measured about an Element.</summary>
    /// <param name="index">The index of an Element.</param>
    private void ForgetMeasurements(int index)
    {
        _measurementCount[index] = 0;
        ForgetMinimums(index);
    }

    /// <summary>Puts the indices of the children of an Element on the child stack.</summary>
    /// <param name="index">The index of the Element.</param>
    /// <param name="count">The number of children.</param>
    /// <returns>The position of the first.</returns>
    private int PushChildren(int index, out int count)
    {
        // The Elements whose children are on the stack lie on one path down the tree, so the children never outnumber the Elements.
        var first = _childStackCount;
        for (var child = _source[index] is null ? _firstChild[index] : None; child != None; child = _nextSibling[child])
        {
            // An Element that takes no room is not the layout's to place.
            if (!IsOutOfFlow(child))
                _childStack[_childStackCount++] = child;
        }

        count = _childStackCount - first;

        return first;
    }

    /// <summary>Gets the rectangle of an Element where no layout places it.</summary>
    /// <param name="index">The index of an Element.</param>
    /// <returns>The rectangle the app gave it, and for a Text the size of its content.</returns>
    private Rect AsGiven(int index) => _kind[index] == ElementKind.Text
        ? _given[index] with { Width = _line[index].Width, Height = _line[index].Height }
        : _given[index];

    /// <summary>Keeps the rectangle a new Element was given.</summary>
    /// <param name="index">The index of the new Element.</param>
    /// <param name="given">The rectangle.</param>
    private void Place(int index, Rect given)
    {
        _given[index] = given;
        _bounds[index] = given;
    }

    /// <summary>Keeps the size of the content of a Text that was shaped.</summary>
    /// <param name="index">The index of the Text.</param>
    /// <param name="line">The size when no width breaks it.</param>
    private void SetLine(int index, LayoutSize line)
    {
        // Content of the same size can still break into another number of lines at a narrower width.
        if (_line[index] == line && !_shaped[index].WasAskedNarrow)
            return;

        _shaped[index].WasAskedNarrow = false;

        _line[index] = line;
        if (_layout[_parent[index]] is null && !IsOutOfFlow(index))
            _bounds[index] = _bounds[index] with { Width = line.Width, Height = line.Height };

        InvalidateSize(index);
    }

    /// <summary>Drops the layout of an Element and what layout kept about it.</summary>
    /// <param name="index">The index of the Element.</param>
    private void ClearLayout(int index)
    {
        if (_layout[index] is not null)
            _layoutCount--;

        _layout[index] = null;
        _given[index] = default;
        _line[index] = default;
        ForgetMeasurements(index);
        _needsArrange[index] = false;
        ClearLayoutValues(index);
        ClearFlowDirection(index);
        ClearPositioning(index);
        ClearScrolling(index);
        ClearVirtual(index);
    }

    /// <summary>Grows the columns of layout, which also makes room for the queue and the child stack of any pass.</summary>
    /// <param name="capacity">The new capacity.</param>
    private void GrowLayout(int capacity)
    {
        GrowScrolling(capacity);
        GrowVirtualization(capacity);
        Array.Resize(ref _layout, capacity);
        Array.Resize(ref _given, capacity);
        Array.Resize(ref _line, capacity);
        Array.Resize(ref _latestMeasurement, capacity);
        Array.Resize(ref _earlierMeasurement, capacity);
        Array.Resize(ref _measurementCount, capacity);
        Array.Resize(ref _needsArrange, capacity);
        Array.Resize(ref _arrangedSize, capacity);
        Array.Resize(ref _layoutQueue, capacity);
        Array.Resize(ref _isQueued, capacity);
        Array.Resize(ref _childStack, capacity);
        GrowLayoutValues(capacity);
        GrowMinimums(capacity);
        GrowFlowDirections(capacity);
        GrowPositioning(capacity);
        GrowTextInheritance(capacity);
    }

    /// <summary>Records why layout must run again.</summary>
    /// <param name="index">The index of the Element the change concerns.</param>
    /// <param name="reason">What happened.</param>
    private void Record(int index, InvalidationReason reason) => InvalidationCauseLog.RecordElement(WindowId, IdOf(index), reason);

    /// <summary>Throws unless constraints allow a size.</summary>
    /// <param name="constraints">The constraints.</param>
    /// <exception cref="ArgumentException">A smallest size is negative, infinite, undefined or larger than the largest.</exception>
    private static void Verify(LayoutConstraints constraints)
    {
        if (!IsExtent(constraints.MinWidth) || !IsExtent(constraints.MinHeight) || !(constraints.MaxWidth >= constraints.MinWidth) || !(constraints.MaxHeight >= constraints.MinHeight))
            throw new ArgumentException($"No size is within {constraints}.", nameof(constraints));
    }

    /// <summary>Gets whether a number can be the width or height of an Element.</summary>
    /// <param name="value">The number.</param>
    /// <returns><see langword="true"/> when it is zero or more and finite.</returns>
    private static bool IsExtent(float value) => value >= 0f && float.IsFinite(value);

    /// <summary>One question a layout asked about the size of an Element, and the answer.</summary>
    /// <param name="Constraints">The constraints.</param>
    /// <param name="Size">The size the Element wanted.</param>
    private readonly record struct Measurement(LayoutConstraints Constraints, LayoutSize Size);
}
