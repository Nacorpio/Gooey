namespace Gooey;

/// <content>Layout.</content>
public readonly partial struct Element
{
    /// <summary>Gets or sets the layout that places the children of the Element. The default is <see langword="null"/>: they stay where they are put.</summary>
    /// <remarks>
    /// <para>
    /// While an Element has a layout, the positions its children were given are ignored, and the sizes they were given
    /// are what they ask the layout for. A child with no size of its own on an axis, <c>0</c>, takes its size from what
    /// it holds, or from the layout. Removing the layout puts the children back where they were given.
    /// </para>
    /// <para>
    /// An Element with a layout and no size of its own takes the size the layout measures. Where its own parent has no
    /// layout, it keeps the position it was given.
    /// </para>
    /// <para>
    /// Layout runs once before a frame, and only for what a change affects. Reading where an Element is runs it at once.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code language="csharp">
    /// var toolbar = window.AddGroup();
    /// toolbar.Layout = new StackLayout { Axis = LayoutAxis.Horizontal, Gap = 4f };
    /// toolbar.AddBox(new Rect(0f, 0f, 24f, 24f), Color.Black);
    /// var second = toolbar.AddBox(new Rect(0f, 0f, 24f, 24f), Color.Black);
    /// Rect placed = ((Element)second).LayoutBounds; // (28, 0, 24, 24)
    /// </code>
    /// </example>
    /// <exception cref="InvalidOperationException">The Element was removed, or the property is set from a thread other than the UI thread or while a layout runs.</exception>
    public ILayout? Layout
    {
        get => _window.Elements.Layout(_id);
        set => _window.SetLayout(_id, value);
    }

    /// <summary>Gets or sets which side of the screen the start of a line is on in the Element and below it. The default is <see cref="FlowDirection.Inherited"/>.</summary>
    /// <remarks>
    /// <para>
    /// It mirrors what the layout of the Element places, and what the layouts below it place, until an Element below
    /// gives another direction. Where the Element itself goes is up to its parent. The property returns what was set.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code language="csharp">
    /// Element chat = window.AddGroup();
    /// chat.Layout = new FlexLayout();
    /// chat.FlowDirection = FlowDirection.Mirrored; // The first child of the row is now the rightmost one.
    /// </code>
    /// </example>
    /// <exception cref="ArgumentOutOfRangeException">The property is set to a value that is not defined.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed, or the property is set from a thread other than the UI thread or while a layout runs.</exception>
    public FlowDirection FlowDirection
    {
        get => _window.Elements.Flow(_id);
        set => _window.SetElementFlowDirection(_id, value);
    }

    /// <summary>Gets where the Element is and how large it is, in physical pixels from the top-left corner of its parent, or of the client area for a child of the window.</summary>
    /// <remarks>
    /// <para>
    /// This is where the next frame draws it, whether a layout placed it or it stands where it was put. A change that
    /// waits for layout is laid out first.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The Element was removed, or a change waits for layout and the property is read from a thread other than the UI thread.</exception>
    public Rect LayoutBounds => _window.GetLayoutBounds(_id);

    /// <summary>Gets the value the Element has of a layout property.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="property">The property.</param>
    /// <returns>The value the Element set, or the default of the property.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="property"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed.</exception>
    public T GetLayoutValue<T>(LayoutProperty<T> property)
    {
        ArgumentNullException.ThrowIfNull(property);

        return _window.Elements.LayoutValue(_id, property);
    }

    /// <summary>Sets a value the Element has for the layout of its parent.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="property">The property.</param>
    /// <param name="value">The value.</param>
    /// <remarks>
    /// <para>The Element keeps the value until it is removed, whether or not its parent has a layout that reads it. A new value lays out the parent again.</para>
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="property"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread or while a layout runs.</exception>
    public void SetLayoutValue<T>(LayoutProperty<T> property, T value)
    {
        ArgumentNullException.ThrowIfNull(property);

        _window.SetElementLayoutValue(_id, property, value);
    }

    /// <summary>Has the layout of the Element asked again at the next frame, after something it depends on changed that the framework cannot see.</summary>
    /// <remarks>
    /// <para>Changes to children, their sizes, their layout values and <see cref="Layout"/> itself need no call to this. It does nothing for an Element without a layout.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread or while a layout runs.</exception>
    public void InvalidateLayout() => _window.InvalidateElementLayout(_id);

    /// <summary>Gets or sets how the Element is positioned. The default is <see cref="Gooey.Positioning.Static"/>.</summary>
    /// <remarks>
    /// <para>
    /// A <see cref="Gooey.Positioning.Relative"/> Element is placed as usual and then moved by <see cref="Offsets"/>. An
    /// <see cref="Gooey.Positioning.Absolute"/> or <see cref="Gooey.Positioning.Fixed"/> Element takes no room in the
    /// layout of its parent, and is placed by <see cref="Offsets"/> within its nearest positioned ancestor, or the window.
    /// Positioned Elements are drawn above those that are not, in the order of CSS stacking contexts (see <see cref="ZIndex"/>).
    /// </para>
    /// </remarks>
    /// <example>
    /// <code language="csharp">
    /// Element badge = card.AddBox(new Rect(0f, 0f, 16f, 16f), Color.White);
    /// badge.Positioning = Positioning.Absolute;
    /// badge.Offsets = new PositionOffsets(Top: -4f, End: -4f); // Over the corner at the end of the card.
    /// </code>
    /// </example>
    /// <exception cref="ArgumentOutOfRangeException">The property is set to a value that is not defined.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed, or the property is set from a thread other than the UI thread or while a layout runs.</exception>
    public Positioning Positioning
    {
        get => _window.Elements.GetPositioning(_id);
        set => _window.SetElementPositioning(_id, value);
    }

    /// <summary>Gets or sets how far the Element is from the edges of its reference, in logical directions. The default leaves every edge free.</summary>
    /// <remarks>
    /// <para>They have no effect on a <see cref="Gooey.Positioning.Static"/> Element, which keeps them for when it is positioned. See <see cref="PositionOffsets"/>.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">An offset is infinite or not a number.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed, or the property is set from a thread other than the UI thread or while a layout runs.</exception>
    public PositionOffsets Offsets
    {
        get => _window.Elements.GetOffsets(_id);
        set => _window.SetElementOffsets(_id, value);
    }

    /// <summary>Gets or sets where the Element is among those drawn over each other. The default is <see langword="null"/>: none.</summary>
    /// <remarks>
    /// <para>
    /// As in CSS, a z-index takes effect on a positioned Element and on a child of an Element with a layout, where it
    /// starts a stacking context: the Element and everything below it are drawn as one layer, behind the layers of a
    /// lower z-index and in front of those of a higher one, across subtrees. Layers of the same z-index follow tree
    /// order. Elements with none are drawn in tree order, positioned ones after those that are not.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code language="csharp">
    /// menu.Positioning = Positioning.Absolute;
    /// menu.ZIndex = 10; // Above everything that has a lower z-index, wherever it is in the tree.
    /// </code>
    /// </example>
    /// <exception cref="InvalidOperationException">The Element was removed, or the property is set from a thread other than the UI thread or while a layout runs.</exception>
    public int? ZIndex
    {
        get => _window.Elements.GetZIndex(_id);
        set => _window.SetElementZIndex(_id, value);
    }
}
