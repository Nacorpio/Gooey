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

    /// <summary>Gets or sets the direction the lines of the Element flow in, which decides where layouts put the start. The default is <see cref="Gooey.FlowDirection.Inherit"/>.</summary>
    /// <remarks>
    /// <para>
    /// A value other than <see cref="Gooey.FlowDirection.Inherit"/> applies to the Element and everything below it, until
    /// a descendant sets another. Layouts below place their children from the right edge where it is
    /// <see cref="Gooey.FlowDirection.Rtl"/>, so one layout serves left-to-right and right-to-left languages.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code language="csharp">
    /// var chat = window.AddGroup();
    /// chat.Layout = new FlexLayout { Gap = 8f };
    /// chat.FlowDirection = FlowDirection.Rtl; // The first child is now at the right edge.
    /// </code>
    /// </example>
    /// <exception cref="InvalidOperationException">The Element was removed, or the property is set from a thread other than the UI thread or while a layout runs.</exception>
    public FlowDirection FlowDirection
    {
        get => _window.Elements.Flow(_id);
        set => _window.SetFlowDirection(_id, value);
    }
}
