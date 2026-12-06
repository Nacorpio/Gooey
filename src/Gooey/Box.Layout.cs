namespace Gooey;

/// <content>Layout.</content>
public readonly partial struct Box
{
    /// <inheritdoc cref="Element.Layout"/>
    public ILayout? Layout
    {
        get => _window.Elements.Layout(_id);
        set => _window.SetLayout(_id, value);
    }

    /// <inheritdoc cref="Element.FlowDirection"/>
    public FlowDirection FlowDirection
    {
        get => _window.Elements.Flow(_id);
        set => _window.SetElementFlowDirection(_id, value);
    }

    /// <inheritdoc cref="Element.LayoutBounds"/>
    public Rect LayoutBounds => _window.GetLayoutBounds(_id);

    /// <inheritdoc cref="Element.Positioning"/>
    public Positioning Positioning
    {
        get => _window.Elements.GetPositioning(_id);
        set => _window.SetElementPositioning(_id, value);
    }

    /// <inheritdoc cref="Element.Offsets"/>
    public PositionOffsets Offsets
    {
        get => _window.Elements.GetOffsets(_id);
        set => _window.SetElementOffsets(_id, value);
    }

    /// <inheritdoc cref="Element.ZIndex"/>
    public int? ZIndex
    {
        get => _window.Elements.GetZIndex(_id);
        set => _window.SetElementZIndex(_id, value);
    }

    /// <summary>Gets or sets what the Element does with content outside its rectangle. The default is <see cref="Gooey.Overflow.Visible"/>.</summary>
    /// <remarks>
    /// <para>
    /// <see cref="Gooey.Overflow.Clip"/> and <see cref="Gooey.Overflow.Scroll"/> clip the Element and everything below it to
    /// its rectangle, including the rounded corners of a Box. An absolute Element is clipped by the Elements between it
    /// and its nearest positioned ancestor, which is its reference, and by the reference itself, and a fixed Element by none.
    /// Where clips nest, the pixels are those of every rectangle, and the corners are the rounded ones of the innermost Element that rounds any.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code language="csharp">
    /// list.Overflow = Overflow.Scroll;
    /// list.ScrollOffset = new Point(0f, 120f); // The content moves up by 120 pixels, with no layout.
    /// </code>
    /// </example>
    /// <exception cref="ArgumentOutOfRangeException">The property is set to a value that is not defined.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed, or the property is set from a thread other than the UI thread or while a layout runs.</exception>
    public Overflow Overflow
    {
        get => _window.Elements.GetOverflow(_id);
        set => _window.SetElementOverflow(_id, value);
    }

    /// <summary>Gets or sets how far the content of a scrolling Element is moved, along its flow and down. The default is <c>(0, 0)</c>.</summary>
    /// <remarks>
    /// <para>
    /// The X axis is logical: it moves the content toward the start, so a right-to-left subtree scrolls from the other
    /// edge. Reading it gives the offset kept inside the content, from <c>(0, 0)</c> to the content size less the viewport
    /// size. Scrolling lays out and measures nothing, and redraws only what it moves. It has an effect only when
    /// <see cref="Overflow"/> is <see cref="Gooey.Overflow.Scroll"/>; the offset asked for is kept until then.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">A coordinate is infinite or not a number.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed, or the property is read or set from a thread other than the UI thread while layout is pending, or set while a layout runs.</exception>
    [SignalBindable]
    public Point ScrollOffset
    {
        get => _window.GetScrollOffset(_id);
        set => _window.SetElementScrollOffset(_id, value);
    }

    /// <summary>Gets the size of the content of the Element: what its children cover from its start and top, and at least its own size.</summary>
    /// <exception cref="InvalidOperationException">The Element was removed, or a change waits for layout and the property is read from a thread other than the UI thread.</exception>
    public LayoutSize ScrollContentSize => _window.GetContentSize(_id);

    /// <summary>Gets the size of the viewport of the Element, which is its own size.</summary>
    /// <exception cref="InvalidOperationException">The Element was removed, or a change waits for layout and the property is read from a thread other than the UI thread.</exception>
    public LayoutSize ScrollViewportSize
    {
        get
        {
            var bounds = LayoutBounds;

            return new LayoutSize(bounds.Width, bounds.Height);
        }
    }
}
