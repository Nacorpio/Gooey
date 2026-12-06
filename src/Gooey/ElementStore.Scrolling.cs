using Gooey.Rendering;

namespace Gooey;

/// <content>
/// Clipping, scrolling and sticky positioning. Scrolling never touches layout: the children of a scrolling Element keep
/// the rectangles layout gave them, and writing the draw list places them where the scroll offset puts them, so a
/// scrolled frame measures and arranges nothing. The same walk works out the clip each Element is drawn through, which
/// is the overlap of the rectangles of the Elements above it that clip, and where a sticky Element is held in view.
/// </content>
internal sealed partial class ElementStore
{
    /// <summary>What each Element does with children that do not fit.</summary>
    private Overflow[] _overflow = new Overflow[InitialCapacity];

    /// <summary>The offset the app asked for on each Element, from the start edge of its content, which is limited to the content only where it is used.</summary>
    private Point[] _scrollRequested = new Point[InitialCapacity];

    /// <summary>How far each scrolling Element moves its children in the last draw list, and <c>0</c> for one that does not scroll.</summary>
    private WindowOrigin[] _scrollShift = new WindowOrigin[InitialCapacity];

    /// <summary>How far each Element is from where the positions of it and its ancestors put it, because ancestors scroll or it is sticky.</summary>
    private WindowOrigin[] _shift = new WindowOrigin[InitialCapacity];

    /// <summary>The number of the clip region each Element is drawn through in the draw list being written, counted from <c>1</c>, or <c>0</c>.</summary>
    private int[] _clipIndex = new int[InitialCapacity];

    /// <summary>The number of the clip region the children of each Element are drawn through in the draw list being written.</summary>
    private int[] _childClipIndex = new int[InitialCapacity];

    /// <summary>The clip each Element is drawn through in the draw list being written, or <see langword="null"/>.</summary>
    private ClipRegion?[] _clip = new ClipRegion?[InitialCapacity];

    /// <summary>The clip each Element was drawn through in the last draw list.</summary>
    private ClipRegion?[] _drawnClip = new ClipRegion?[InitialCapacity];

    /// <summary>The clip the children of each Element are drawn through in the draw list being written.</summary>
    private ClipRegion?[] _childClip = new ClipRegion?[InitialCapacity];

    /// <summary>Gets the number of Elements that clip or scroll, which is the most clip regions a draw list holds.</summary>
    public int ClipperCount { get; private set; }

    /// <summary>Gets the number of clip regions the last draw list holds.</summary>
    public int ClipCount { get; private set; }

    /// <summary>Gets what an Element does with children that do not fit.</summary>
    /// <param name="id">The Element.</param>
    /// <returns>The overflow.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public Overflow GetOverflow(ElementId id) => _overflow[Index(id)];

    /// <summary>Changes what an Element does with children that do not fit.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="overflow">The overflow.</param>
    /// <returns><see langword="true"/> when it is another than before.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public bool SetOverflow(ElementId id, Overflow overflow)
    {
        var index = Index(id);
        var old = _overflow[index];
        if (old == overflow)
            return false;

        _overflow[index] = overflow;
        ClipperCount += (overflow == Overflow.Visible ? 0 : 1) - (old == Overflow.Visible ? 0 : 1);
        Record(index, InvalidationReason.OverflowChanged);
        MarkSubtreeDamaged(index);

        return true;
    }

    /// <summary>Gets the offset a scrolling Element shows its content at.</summary>
    /// <param name="id">The Element.</param>
    /// <returns>The offset the app set, kept inside the content, or <c>(0, 0)</c> for an Element that does not scroll.</returns>
    /// <remarks>Layout must be up to date.</remarks>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public Point GetScrollOffset(ElementId id)
    {
        var index = Index(id);

        return _overflow[index] == Overflow.Scroll ? ScrollOffsetOf(index, ContentSizeOf(index)) : default;
    }

    /// <summary>Asks for an offset to show the content of an Element at.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="offset">The offset from the start edge of the content, which is kept as it is and limited to the content when it is used.</param>
    /// <returns><see langword="true"/> when the request is another than before.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public bool SetScrollOffset(ElementId id, Point offset)
    {
        var index = Index(id);
        if (_scrollRequested[index] == offset)
            return false;

        _scrollRequested[index] = offset;
        Record(index, InvalidationReason.ScrollOffsetChanged);

        return _overflow[index] == Overflow.Scroll;
    }

    /// <summary>Gets the size of what an Element holds, which a scrolling Element shows part of.</summary>
    /// <param name="id">The Element.</param>
    /// <returns>The size of the Element, or larger on an axis where its children reach out of it toward the end.</returns>
    /// <remarks>Layout must be up to date.</remarks>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public LayoutSize GetContentSize(ElementId id) => ContentSizeOf(Index(id));

    /// <summary>Gets the size of the part of the content an Element shows.</summary>
    /// <param name="id">The Element.</param>
    /// <returns>The size of its rectangle.</returns>
    /// <remarks>Layout must be up to date.</remarks>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public LayoutSize GetViewportSize(ElementId id)
    {
        var index = Index(id);

        return new LayoutSize(_bounds[index].Width, _bounds[index].Height);
    }

    /// <summary>Gets where an Element is within the window now, whether or not a frame has drawn it there.</summary>
    /// <param name="index">The index of the Element.</param>
    /// <returns>Where the positions, scrolling and sticky positioning of it and its ancestors put it.</returns>
    private Placement PlacementOf(int index)
    {
        if (index == None)
            return default;

        return Place(index, PlacementOf(_parent[index]), cached: false);
    }

    /// <summary>Works out where an Element is within the window, and how far it moves what it holds.</summary>
    /// <param name="index">The index of the Element.</param>
    /// <param name="parent">Where its parent is, and how far its parent moves it.</param>
    /// <param name="cached">Whether the draw list being written has placed every Element above it, so their places are read instead of worked out again.</param>
    /// <returns>Its place.</returns>
    private Placement Place(int index, in Placement parent, bool cached)
    {
        var bounds = _bounds[index];
        WindowOrigin origin;
        WindowOrigin shift;
        if (_positioning[index] == Positioning.Fixed)
        {
            // A fixed Element is placed within the window, so what its ancestors scroll or hold in view does not move it.
            origin = new WindowOrigin(parent.Origin.X - parent.Shift.X + bounds.X, parent.Origin.Y - parent.Shift.Y + bounds.Y);
            shift = default;
        }
        else
        {
            origin = new WindowOrigin(parent.Origin.X + parent.Translate.X + bounds.X, parent.Origin.Y + parent.Translate.Y + bounds.Y);
            shift = new WindowOrigin(parent.Shift.X + parent.Translate.X, parent.Shift.Y + parent.Translate.Y);
            if (_positioning[index] == Positioning.Sticky)
            {
                var (x, y) = StickyShift(index, origin, parent, cached);
                origin = new WindowOrigin(origin.X + x, origin.Y + y);
                shift = new WindowOrigin(shift.X + x, shift.Y + y);
            }
        }

        var translate = default(WindowOrigin);
        if (_overflow[index] == Overflow.Scroll)
        {
            var offset = ScrollOffsetOf(index, ContentSizeOf(index));

            // Scrolling toward the end moves the content toward the start, which is the right in a mirrored flow.
            translate = _isMirrored[index] ? new WindowOrigin(offset.X, -offset.Y) : new WindowOrigin(-offset.X, -offset.Y);
        }

        return new Placement(origin, shift, translate);
    }

    /// <summary>Gets how far a sticky Element is moved to stay in view.</summary>
    /// <param name="index">The index of the Element.</param>
    /// <param name="origin">Where its parent's layout and scrolling put it.</param>
    /// <param name="parent">Where its parent is.</param>
    /// <param name="cached">Whether the places of the Elements above it are read from the draw list being written.</param>
    /// <returns>The distances along x and y, which keep it inside its parent.</returns>
    private (double X, double Y) StickyShift(int index, WindowOrigin origin, in Placement parent, bool cached)
    {
        var offsets = _offsets[index];
        if (offsets == default)
            return default;

        // The part of the window the Element sticks within: the nearest Element above that scrolls, or the window.
        var parentIndex = _parent[index];
        var scroller = parentIndex;
        while (scroller != None && _overflow[scroller] != Overflow.Scroll)
            scroller = _parent[scroller];

        var port = scroller == None ? default : cached ? _origin[scroller] : PlacementOf(scroller).Origin;
        var portSize = scroller == None ? _rootSize : new LayoutSize(_bounds[scroller].Width, _bounds[scroller].Height);
        var mirrored = _isMirrored[parentIndex];
        var size = _bounds[index];

        // Offsets are logical, so the start edge is the right one in a mirrored flow.
        var left = mirrored ? offsets.End : offsets.Start;
        var right = mirrored ? offsets.Start : offsets.End;
        var x = Hold(origin.X, size.Width, port.X, portSize.Width, left, right);
        var y = Hold(origin.Y, size.Height, port.Y, portSize.Height, offsets.Top, offsets.Bottom);

        // A section holds its sticky Elements: they leave with it. The content of a scrolling Element is that section for its own children.
        if (parentIndex != scroller || scroller == None)
        {
            var parentSize = parentIndex == None ? _rootSize : new LayoutSize(_bounds[parentIndex].Width, _bounds[parentIndex].Height);
            x = Keep(x, origin.X, size.Width, parent.Origin.X, parentSize.Width);
            y = Keep(y, origin.Y, size.Height, parent.Origin.Y, parentSize.Height);
        }

        return (x, y);
    }

    /// <summary>Gets how far to move an Element along one axis so it is inside a viewport by the distances that were set.</summary>
    /// <param name="position">Where the Element starts, within the window.</param>
    /// <param name="length">The length of the Element.</param>
    /// <param name="viewport">Where the viewport starts, within the window.</param>
    /// <param name="viewportLength">The length of the viewport.</param>
    /// <param name="low">The least distance from the low edge of the viewport, or <see langword="null"/> for none.</param>
    /// <param name="high">The least distance from the high edge of the viewport, or <see langword="null"/> for none.</param>
    /// <returns>The distance to move, where the low edge wins when the Element does not fit.</returns>
    private static double Hold(double position, double length, double viewport, double viewportLength, float? low, float? high)
    {
        var shift = 0d;
        if (low.HasValue)
            shift = Math.Max(0d, viewport + low.Value - position);

        if (shift == 0d && high.HasValue)
            shift = Math.Min(0d, viewport + viewportLength - high.Value - (position + length));

        return shift;
    }

    /// <summary>Limits how far an Element moves along one axis so it stays inside the Element that holds it.</summary>
    /// <param name="shift">The distance it would move.</param>
    /// <param name="position">Where the Element starts, within the window.</param>
    /// <param name="length">The length of the Element.</param>
    /// <param name="section">Where the Element that holds it starts, within the window.</param>
    /// <param name="sectionLength">The length of the Element that holds it.</param>
    /// <returns>The distance to move.</returns>
    private static double Keep(double shift, double position, double length, double section, double sectionLength)
    {
        if (shift > 0d)
            return Math.Max(0d, Math.Min(shift, section + sectionLength - (position + length)));

        return shift < 0d ? Math.Min(0d, Math.Max(shift, section - position)) : 0d;
    }

    /// <summary>Gets the size of what an Element holds.</summary>
    /// <param name="index">The index of the Element.</param>
    /// <returns>The size of the Element, or larger where its children reach out toward the end.</returns>
    private LayoutSize ContentSizeOf(int index)
    {
        var size = new LayoutSize(_bounds[index].Width, _bounds[index].Height);
        var mirrored = _isMirrored[index];
        var start = 0f;
        var end = size.Width;
        var bottom = size.Height;
        for (var child = _firstChild[index]; child != None; child = _nextSibling[child])
        {
            // Fixed Elements are placed within the window, not within what holds them.
            if (_positioning[child] == Positioning.Fixed)
                continue;

            var bounds = _bounds[child];
            start = Math.Min(start, bounds.X);
            end = Math.Max(end, bounds.X + bounds.Width);
            bottom = Math.Max(bottom, bounds.Y + bounds.Height);
        }

        // A mirrored Element starts at its right edge, so its content reaches out to the left.
        return new LayoutSize(mirrored ? size.Width - start : end, bottom);
    }

    /// <summary>Limits the offset asked for to the content.</summary>
    /// <param name="index">The index of the Element.</param>
    /// <param name="content">The size of the content.</param>
    /// <returns>The offset, from zero to what scrolls the end of the content into view.</returns>
    private Point ScrollOffsetOf(int index, LayoutSize content)
    {
        var requested = _scrollRequested[index];
        var maxX = Math.Max(0f, content.Width - _bounds[index].Width);
        var maxY = Math.Max(0f, content.Height - _bounds[index].Height);

        return new Point(Math.Clamp(requested.X, 0f, maxX), Math.Clamp(requested.Y, 0f, maxY));
    }

    /// <summary>Works out the clip an Element is drawn through, and the clip of what it holds, from the clip of its parent.</summary>
    /// <param name="index">The index of the Element, whose origin is up to date.</param>
    /// <param name="clips">The clip regions of the draw list being written, which a clip of the Element is added to.</param>
    private void ClipFor(int index, ClipRegion[] clips)
    {
        var parent = _parent[index];
        var fixedInWindow = _positioning[index] == Positioning.Fixed;
        ClipRegion? clip = fixedInWindow || parent == None ? null : _childClip[parent];
        _clip[index] = clip;
        _clipIndex[index] = fixedInWindow || parent == None ? 0 : _childClipIndex[parent];

        if (_overflow[index] == Overflow.Visible)
        {
            _childClip[index] = clip;
            _childClipIndex[index] = _clipIndex[index];
            return;
        }

        var position = _origin[index].ToPoint();
        var region = Combine(clip, new Rect(position.X, position.Y, _bounds[index].Width, _bounds[index].Height), _cornerRadius[index]);
        clips[ClipCount++] = region;
        _childClip[index] = region;
        _childClipIndex[index] = ClipCount;
    }

    /// <summary>Gets the clip of an Element that clips inside another clip.</summary>
    /// <param name="outer">The clip it is drawn through, or <see langword="null"/> for none.</param>
    /// <param name="rectangle">The rectangle of the Element, within the window.</param>
    /// <param name="cornerRadius">The corner radius of the Element.</param>
    /// <returns>The overlap, with the corners of the clip whose edges it has.</returns>
    private static ClipRegion Combine(ClipRegion? outer, Rect rectangle, float cornerRadius)
    {
        if (outer is not { } other)
            return new ClipRegion(rectangle, cornerRadius);

        var left = Math.Max(other.Bounds.X, rectangle.X);
        var top = Math.Max(other.Bounds.Y, rectangle.Y);
        var right = Math.Min(other.Bounds.X + other.Bounds.Width, rectangle.X + rectangle.Width);
        var bottom = Math.Min(other.Bounds.Y + other.Bounds.Height, rectangle.Y + rectangle.Height);
        var overlap = new Rect(left, top, Math.Max(0f, right - left), Math.Max(0f, bottom - top));

        var isOwn = overlap == rectangle;
        var isOuter = overlap == other.Bounds;
        var radius = isOwn && isOuter ? Math.Max(cornerRadius, other.CornerRadius) : isOwn ? cornerRadius : isOuter ? other.CornerRadius : 0f;

        return new ClipRegion(overlap, radius);
    }

    /// <summary>Gets the pixels that the damage of an Element is limited to.</summary>
    /// <param name="clip">The clip the Element is drawn through now.</param>
    /// <param name="drawn">The clip it was drawn through in the last draw list.</param>
    /// <returns>Both clips together, or <see langword="null"/> when it was or is not clipped, which limits nothing.</returns>
    private static PixelRect? LimitOf(ClipRegion? clip, ClipRegion? drawn)
    {
        if (clip is not { } now || drawn is not { } before)
            return null;

        return PixelRect.Covering(now.Bounds, 1).Union(PixelRect.Covering(before.Bounds, 1));
    }

    /// <summary>Forgets the overflow and scroll offset of a removed or emptied Element.</summary>
    /// <param name="index">The index of the Element.</param>
    private void ClearScrolling(int index)
    {
        if (_overflow[index] != Overflow.Visible)
            ClipperCount--;

        _overflow[index] = Overflow.Visible;
        _scrollRequested[index] = default;
        _scrollShift[index] = default;
        _shift[index] = default;
        _clip[index] = null;
        _drawnClip[index] = null;
        _childClip[index] = null;
        _clipIndex[index] = 0;
        _childClipIndex[index] = 0;
    }

    /// <summary>Grows the columns of overflow, scrolling and clips.</summary>
    /// <param name="capacity">The new capacity.</param>
    private void GrowScrolling(int capacity)
    {
        Array.Resize(ref _overflow, capacity);
        Array.Resize(ref _scrollRequested, capacity);
        Array.Resize(ref _scrollShift, capacity);
        Array.Resize(ref _shift, capacity);
        Array.Resize(ref _clipIndex, capacity);
        Array.Resize(ref _childClipIndex, capacity);
        Array.Resize(ref _clip, capacity);
        Array.Resize(ref _drawnClip, capacity);
        Array.Resize(ref _childClip, capacity);
    }

    /// <summary>Where an Element is within the window, how far scrolling and sticky positioning moved it, and how far it moves what it holds.</summary>
    /// <param name="Origin">The top-left corner of the Element within the window.</param>
    /// <param name="Shift">How far the Element is from where the positions of it and its ancestors put it.</param>
    /// <param name="Translate">How far the Element moves its children, because it scrolls.</param>
    private readonly record struct Placement(WindowOrigin Origin, WindowOrigin Shift, WindowOrigin Translate);
}
