namespace Gooey;

/// <content>
/// The smallest sizes the content of Elements can take, which a layout asks for before it shrinks a child. Each Element
/// keeps two for each axis until something it holds changes, as it does of measured sizes.
/// </content>
internal sealed partial class ElementStore
{
    /// <summary>The latest smallest extents of each Element, one for each <see cref="LayoutAxis"/> at twice its index, plus the axis.</summary>
    private Minimum[] _latestMinimum = new Minimum[2 * InitialCapacity];

    /// <summary>The smallest extents before the latest, laid out as the latest are.</summary>
    private Minimum[] _earlierMinimum = new Minimum[2 * InitialCapacity];

    /// <summary>The number of kept answers that still hold for each axis of each Element, laid out as the latest are.</summary>
    private byte[] _minimumCount = new byte[2 * InitialCapacity];

    /// <summary>Gets the room the layout of an Element keeps inside its edges.</summary>
    /// <param name="index">The index of an Element.</param>
    /// <returns>The room, which is none without a layout.</returns>
    internal LayoutInsets PaddingOf(int index) => _layout[index]?.Padding ?? default;

    /// <summary>Gets the smallest extent the content of an Element can take, from a kept answer if the question was asked before and nothing changed.</summary>
    /// <param name="index">The index of an Element.</param>
    /// <param name="axis">The axis asked about.</param>
    /// <param name="across">The extent on the other axis, which may be infinite.</param>
    /// <returns>The extent.</returns>
    /// <exception cref="InvalidOperationException">A layout gave an infinite or undefined extent.</exception>
    internal float MeasureMinimum(int index, LayoutAxis axis, float across)
    {
        var slot = (2 * index) + (int)axis;
        var count = _minimumCount[slot];
        if (count > 0 && _latestMinimum[slot].Across == across)
            return _latestMinimum[slot].Extent;

        if (count > 1 && _earlierMinimum[slot].Across == across)
            return _earlierMinimum[slot].Extent;

        var extent = ComputeMinimum(index, axis, across);

        _earlierMinimum[slot] = _latestMinimum[slot];
        _latestMinimum[slot] = new Minimum(across, extent);
        _minimumCount[slot] = (byte)Math.Min(count + 1, 2);

        return extent;
    }

    /// <summary>Works out the smallest extent the content of an Element can take.</summary>
    /// <param name="index">The index of an Element.</param>
    /// <param name="axis">The axis asked about.</param>
    /// <param name="across">The extent on the other axis, which may be infinite.</param>
    /// <returns>The extent.</returns>
    /// <exception cref="InvalidOperationException">The layout gave an infinite or undefined extent.</exception>
    private float ComputeMinimum(int index, LayoutAxis axis, float across)
    {
        if (_kind[index] == ElementKind.Text)
            return TextMinimum(index, axis, across);

        if (_layout[index] is not { } layout)
        {
            var picture = _kind[index] == ElementKind.Image ? PictureSize(index) : default;

            return axis == LayoutAxis.Horizontal ? picture.Width : picture.Height;
        }

        var own = OwnSize(index);
        var ownAcross = axis == LayoutAxis.Horizontal ? own.Height : own.Width;

        var first = PushChildren(index, out var count);
        float extent;
        try
        {
            extent = layout.MeasureMinimum(new LayoutChildren(this, first, count), axis, ownAcross > 0f ? ownAcross : across);
        }
        finally
        {
            _childStackCount = first;
        }

        if (!float.IsFinite(extent))
            throw new InvalidOperationException($"The layout {layout.GetType().Name} measured a smallest extent of {extent}, which is not finite.");

        return Math.Max(extent, 0f);
    }

    /// <summary>
    /// Works out the smallest extent of a Text: as narrow as its longest word, and as high as its lines at a width. A
    /// Text that stays on one line takes no less than that line.
    /// </summary>
    /// <param name="index">The index of a Text.</param>
    /// <param name="axis">The axis asked about.</param>
    /// <param name="across">The extent on the other axis, which may be infinite.</param>
    /// <returns>The extent, in whole pixels.</returns>
    private float TextMinimum(int index, LayoutAxis axis, float across)
    {
        var line = _line[index];
        if (_wrapping[index] != TextWrapping.Wrap)
            return MathF.Ceiling(axis == LayoutAxis.Horizontal ? line.Width : line.Height);

        var shaped = _shaped[index];
        shaped.WasAskedNarrow = true;
        if (axis == LayoutAxis.Horizontal)
            return MathF.Ceiling(shaped.LongestWord);

        return MathF.Ceiling(across < line.Width ? shaped.Wrap(_shaper, across).Height : line.Height);
    }

    /// <summary>Gets whether a layout above asked for a smallest extent of an Element that still holds.</summary>
    /// <param name="index">The index of an Element.</param>
    /// <returns><see langword="true"/> when it did.</returns>
    private bool HasMinimum(int index) => (_minimumCount[2 * index] | _minimumCount[(2 * index) + 1]) != 0;

    /// <summary>Drops the smallest extents kept for an Element.</summary>
    /// <param name="index">The index of an Element.</param>
    private void ForgetMinimums(int index)
    {
        _minimumCount[2 * index] = 0;
        _minimumCount[(2 * index) + 1] = 0;
    }

    /// <summary>Grows the columns of smallest extents.</summary>
    /// <param name="capacity">The new capacity.</param>
    private void GrowMinimums(int capacity)
    {
        Array.Resize(ref _latestMinimum, 2 * capacity);
        Array.Resize(ref _earlierMinimum, 2 * capacity);
        Array.Resize(ref _minimumCount, 2 * capacity);
    }

    /// <summary>One question a layout asked about the smallest extent of an Element, and the answer.</summary>
    /// <param name="Across">The extent on the other axis.</param>
    /// <param name="Extent">The smallest extent.</param>
    private readonly record struct Minimum(float Across, float Extent);
}
