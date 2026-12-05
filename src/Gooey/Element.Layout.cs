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
}
