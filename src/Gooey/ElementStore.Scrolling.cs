using Gooey.Rendering;

namespace Gooey;

/// <content>
/// Overflow, scrolling and sticky positioning. A scrolling Element keeps the shift of its children, which the draw list
/// adds to their origins, so scrolling measures and arranges nothing. Clips are written with the draw list, one for each
/// Element that clips, and each Element names the clip it is drawn within.
/// </content>
internal sealed partial class ElementStore
{
    /// <summary>What each Element does with content outside its rectangle.</summary>
    private Overflow[] _overflow = new Overflow[InitialCapacity];

    /// <summary>The offset the app asked each scrolling Element for, which the content size may limit.</summary>
    private Point[] _scrollRequest = new Point[InitialCapacity];

    /// <summary>The size of the content of each scrolling Element, as the last pass measured it.</summary>
    private LayoutSize[] _scrollContent = new LayoutSize[InitialCapacity];

    /// <summary>How far each scrolling Element moves its children along x, in physical pixels: negative when it scrolls toward the end of a standard flow.</summary>
    private float[] _shiftX = new float[InitialCapacity];

    /// <summary>How far each scrolling Element moves its children along y, in physical pixels.</summary>
    private float[] _shiftY = new float[InitialCapacity];

    /// <summary>How far each sticky Element is moved along x from where it is placed.</summary>
    private float[] _stickX = new float[InitialCapacity];

    /// <summary>How far each sticky Element is moved along y from where it is placed.</summary>
    private float[] _stickY = new float[InitialCapacity];

    /// <summary>The clip each Element is drawn within, as an index of the clip table, while some Element clips.</summary>
    private int[] _clipIndex = new int[InitialCapacity];

    /// <summary>The clip the children of each Element are drawn within, which is its own when it does not clip.</summary>
    private int[] _childClip = new int[InitialCapacity];

    /// <summary>The Elements that scroll, in no order.</summary>
    private int[] _scrollers = new int[InitialCapacity];

    /// <summary>The place of each scrolling Element on <see cref="_scrollers"/>.</summary>
    private int[] _scrollerSlot = new int[InitialCapacity];

    /// <summary>The number of Elements on <see cref="_scrollers"/>.</summary>
    private int _scrollerCount;

    /// <summary>The clips of the draw list being written, which belong to its buffer.</summary>
    private ClipRegion[] _clipTable = [];

    /// <summary>Gets the number of Elements that clip or scroll.</summary>
    public int OverflowCount { get; private set; }

    /// <summary>Gets the number of clips the last draw list wrote, with the first that means no clip, or <c>0</c> when no Element clips.</summary>
    public int ClipCount { get; private set; }

    /// <summary>Gets what an Element does with content outside its rectangle.</summary>
    /// <param name="id">The Element.</param>
    /// <returns>The overflow.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public Overflow GetOverflow(ElementId id) => _overflow[Index(id)];

    /// <summary>Changes what an Element does with content outside its rectangle.</summary>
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
        OverflowCount += (overflow == Overflow.Visible ? 0 : 1) - (old == Overflow.Visible ? 0 : 1);
        if (overflow == Overflow.Scroll)
        {
            _scrollerSlot[index] = _scrollerCount;
            _scrollers[_scrollerCount++] = index;
            ResolveScroll(index);
        }
        else if (old == Overflow.Scroll)
        {
            RemoveScroller(index);
        }

        Record(index, InvalidationReason.OverflowChanged);
        MarkSubtreeDamaged(index);

        return true;
    }

    /// <summary>Gets the offset of the content of an Element, kept inside the content.</summary>
    /// <param name="id">The Element.</param>
    /// <returns>The offset along the flow of the Element and down, which is <c>(0, 0)</c> for an Element that does not scroll.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public Point GetScrollOffset(ElementId id)
    {
        var index = Index(id);
        if (_overflow[index] != Overflow.Scroll)
            return default;

        ResolveScroll(index);

        return new Point(Math.Abs(_shiftX[index]), -_shiftY[index]);
    }

    /// <summary>Changes the offset of the content of an Element.</summary>
    /// <param name="id">The Element.</param>
    /// <param name="offset">The offset along the flow of the Element and down, which the content size limits when the Element is laid out.</param>
    /// <returns><see langword="true"/> when it is another than the last one asked for, so a frame must follow.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public bool SetScrollOffset(ElementId id, Point offset)
    {
        var index = Index(id);
        if (_scrollRequest[index] == offset)
            return false;

        _scrollRequest[index] = offset;
        if (_overflow[index] != Overflow.Scroll)
            return false;

        Record(index, InvalidationReason.ScrollOffsetChanged);
        ResolveScroll(index);

        // A virtualized Element below builds what the new view shows.
        _virtualPending |= _virtualCount > 0;

        return true;
    }

    /// <summary>Gets the size of the content of an Element.</summary>
    /// <param name="id">The Element.</param>
    /// <returns>The size of what its children cover from its start and top, at least its own size.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public LayoutSize GetContentSize(ElementId id)
    {
        var index = Index(id);
        ResolveScroll(index);

        return _scrollContent[index];
    }

    /// <summary>Works out the content size of an Element and the shift of its children, and keeps the offset inside the content.</summary>
    /// <param name="index">The index of the Element.</param>
    private void ResolveScroll(int index)
    {
        var width = _bounds[index].Width;
        var height = _bounds[index].Height;

        // Only what a layout places is mirrored, so content that is not placed by one starts at the left edge.
        var isMirrored = _layout[index] is not null && _isMirrored[index];
        var contentWidth = width;
        var contentHeight = height;
        for (var child = _firstChild[index]; child != None; child = _nextSibling[child])
        {
            // A child kept for later is not part of the content.
            if (_hidden[child])
                continue;

            var bounds = _bounds[child];
            contentWidth = Math.Max(contentWidth, isMirrored ? width - bounds.X : bounds.X + bounds.Width);
            contentHeight = Math.Max(contentHeight, bounds.Y + bounds.Height);
        }

        _scrollContent[index] = new LayoutSize(contentWidth, contentHeight);
        if (_overflow[index] != Overflow.Scroll)
            return;

        var request = _scrollRequest[index];
        var x = Math.Clamp(request.X, 0f, contentWidth - width);
        var y = Math.Clamp(request.Y, 0f, contentHeight - height);
        _shiftX[index] = isMirrored ? x : -x;
        _shiftY[index] = -y;
    }

    /// <summary>Works out the content size and offset of every scrolling Element, after layout.</summary>
    private void ResolveScrollers()
    {
        for (var i = 0; i < _scrollerCount; i++)
            ResolveScroll(_scrollers[i]);
    }

    /// <summary>Takes an Element off the list of those that scroll.</summary>
    /// <param name="index">The index of the Element.</param>
    private void RemoveScroller(int index)
    {
        var last = _scrollers[--_scrollerCount];
        _scrollers[_scrollerSlot[index]] = last;
        _scrollerSlot[last] = _scrollerSlot[index];
        _shiftX[index] = 0f;
        _shiftY[index] = 0f;
    }

    /// <summary>Works out how far a sticky Element is moved to stay in the view of its scrolling ancestor while its parent is in view.</summary>
    /// <param name="index">The index of the Element, whose ancestors are up to date.</param>
    private void ComputeSticky(int index)
    {
        var scroller = _parent[index];
        while (scroller != None && _overflow[scroller] != Overflow.Scroll)
            scroller = _parent[scroller];

        if (scroller == None)
        {
            _stickX[index] = 0f;
            _stickY[index] = 0f;

            return;
        }

        var isMirrored = _layout[scroller] is not null && _isMirrored[scroller];
        var offsets = _offsets[index];
        var left = isMirrored ? offsets.End : offsets.Start;
        var right = isMirrored ? offsets.Start : offsets.End;

        // Where the Element is placed, and the part of the content its parent covers, in the coordinates of the content.
        var (x, y) = ContentPosition(index, scroller, includeOwnStick: false);
        var width = _bounds[index].Width;
        var height = _bounds[index].Height;
        var section = _parent[index];
        float sectionX, sectionY, sectionWidth, sectionHeight;
        if (section == scroller)
        {
            (sectionWidth, sectionHeight) = (_scrollContent[scroller].Width, _scrollContent[scroller].Height);
            (sectionX, sectionY) = (isMirrored ? _bounds[scroller].Width - sectionWidth : 0f, 0f);
        }
        else
        {
            (sectionX, sectionY) = ContentPosition(section, scroller, includeOwnStick: true);
            (sectionWidth, sectionHeight) = (_bounds[section].Width, _bounds[section].Height);
        }

        var viewLeft = -_shiftX[scroller];
        var viewTop = -_shiftY[scroller];
        _stickX[index] = Stick(x, width, viewLeft, _bounds[scroller].Width, left, right, sectionX, sectionWidth);
        _stickY[index] = Stick(y, height, viewTop, _bounds[scroller].Height, offsets.Top, offsets.Bottom, sectionY, sectionHeight);
    }

    /// <summary>Works out how far to move an Element along one axis to keep it in view.</summary>
    /// <param name="place">Where the Element starts, in the coordinates of the content.</param>
    /// <param name="size">The size of the Element.</param>
    /// <param name="viewStart">Where the view starts, in the coordinates of the content.</param>
    /// <param name="viewSize">The size of the view.</param>
    /// <param name="before">The distance to keep from the start of the view, or <see langword="null"/> to keep none.</param>
    /// <param name="after">The distance to keep from the end of the view, or <see langword="null"/> to keep none.</param>
    /// <param name="sectionStart">Where the section the Element sticks within starts.</param>
    /// <param name="sectionSize">The size of the section.</param>
    /// <returns>The distance to move it, which keeps it inside the section.</returns>
    private static float Stick(float place, float size, float viewStart, float viewSize, float? before, float? after, float sectionStart, float sectionSize)
    {
        var moved = place;
        if (before.HasValue)
            moved = Math.Max(moved, viewStart + before.Value);

        if (after.HasValue)
            moved = Math.Min(moved, viewStart + viewSize - after.Value - size);

        // A sticky Element leaves the place it has only to stay in view, and never leaves its section.
        if (moved > place)
            moved = Math.Max(place, Math.Min(moved, sectionStart + sectionSize - size));
        else if (moved < place)
            moved = Math.Min(place, Math.Max(moved, sectionStart));

        return moved - place;
    }

    /// <summary>Gets where an Element is placed within the content of a scrolling ancestor.</summary>
    /// <param name="index">The index of the Element.</param>
    /// <param name="scroller">The index of the scrolling ancestor.</param>
    /// <param name="includeOwnStick">Whether the distance a sticky Element is moved counts.</param>
    /// <returns>The top-left corner, from the start of the content.</returns>
    private (float X, float Y) ContentPosition(int index, int scroller, bool includeOwnStick)
    {
        var (x, y) = (0f, 0f);
        for (var i = index; i != scroller; i = _parent[i])
        {
            x += _bounds[i].X;
            y += _bounds[i].Y;
            if (includeOwnStick || i != index)
            {
                x += _stickX[i];
                y += _stickY[i];
            }
        }

        return (x, y);
    }

    /// <summary>Gets where an Element is when only the rectangles of it and its ancestors count, with no scrolling and no sticking.</summary>
    /// <param name="index">The index of the Element.</param>
    /// <returns>The origin.</returns>
    private WindowOrigin PlainOrigin(int index)
    {
        var origin = default(WindowOrigin);
        for (var i = index; i != None; i = _parent[i])
            origin = origin.Offset(_bounds[i]);

        return origin;
    }

    /// <summary>Works out the clip an Element is drawn within, and the clip its children are.</summary>
    /// <param name="index">The index of the Element, whose origin is up to date.</param>
    private void UpdateClip(int index)
    {
        // A fixed Element belongs to the window, and an absolute one is clipped by the Elements down from its reference.
        var applied = _positioning[index] switch
        {
            Positioning.Fixed => 0,
            Positioning.Absolute => _childClip[ReferenceOf(index)],
            _ => _childClip[_parent[index]],
        };
        _clipIndex[index] = applied;
        if (_overflow[index] == Overflow.Visible)
        {
            _childClip[index] = applied;

            return;
        }

        var rectangle = WindowBounds(index);
        var radius = _kind[index] is ElementKind.Box or ElementKind.Image ? Math.Min(_cornerRadius[index], Math.Min(rectangle.Width, rectangle.Height) / 2f) : 0f;
        _childClip[index] = AddClip(applied, rectangle, radius);
    }

    /// <summary>Adds the clip of an Element inside another clip.</summary>
    /// <param name="outer">The clip the Element is drawn within.</param>
    /// <param name="rectangle">The rectangle of the Element.</param>
    /// <param name="radius">The radius of its corners.</param>
    /// <returns>The index of the new clip.</returns>
    private int AddClip(int outer, Rect rectangle, float radius)
    {
        var around = _clipTable[outer];
        var left = Math.Max(rectangle.X, around.Bounds.X);
        var top = Math.Max(rectangle.Y, around.Bounds.Y);
        var right = Math.Min(rectangle.X + rectangle.Width, around.Bounds.X + around.Bounds.Width);
        var bottom = Math.Min(rectangle.Y + rectangle.Height, around.Bounds.Y + around.Bounds.Height);
        var bounds = new Rect(left, top, Math.Max(0f, right - left), Math.Max(0f, bottom - top));
        var index = ClipCount++;
        _clipTable[index] = radius > 0f ? new ClipRegion(bounds, rectangle, radius) : new ClipRegion(bounds, around.CornerBounds, around.CornerRadius);

        return index;
    }

    /// <summary>Starts the clips of a draw list, which hold the clip that means none.</summary>
    /// <param name="clips">The clips of the buffer, with room for <see cref="OverflowCount"/> and one more.</param>
    private void BeginClips(ClipRegion[] clips)
    {
        _clipTable = clips;
        if (OverflowCount == 0)
        {
            ClipCount = 0;

            return;
        }

        clips[0] = ClipRegion.Unclipped;
        ClipCount = 1;
        _childClip[None] = 0;
    }

    /// <summary>Forgets the overflow and scrolling of a removed or emptied Element.</summary>
    /// <param name="index">The index of the Element.</param>
    private void ClearScrolling(int index)
    {
        if (_overflow[index] == Overflow.Scroll)
            RemoveScroller(index);

        if (_overflow[index] != Overflow.Visible)
            OverflowCount--;

        _overflow[index] = Overflow.Visible;
        _scrollRequest[index] = default;
        _scrollContent[index] = default;
        _shiftX[index] = 0f;
        _shiftY[index] = 0f;
        _stickX[index] = 0f;
        _stickY[index] = 0f;
        _clipIndex[index] = 0;
        _childClip[index] = 0;
    }

    /// <summary>Grows the columns of overflow and scrolling.</summary>
    /// <param name="capacity">The new capacity.</param>
    private void GrowScrolling(int capacity)
    {
        Array.Resize(ref _overflow, capacity);
        Array.Resize(ref _scrollRequest, capacity);
        Array.Resize(ref _scrollContent, capacity);
        Array.Resize(ref _shiftX, capacity);
        Array.Resize(ref _shiftY, capacity);
        Array.Resize(ref _stickX, capacity);
        Array.Resize(ref _stickY, capacity);
        Array.Resize(ref _clipIndex, capacity);
        Array.Resize(ref _childClip, capacity);
        Array.Resize(ref _scrollers, capacity);
        Array.Resize(ref _scrollerSlot, capacity);
    }
}
