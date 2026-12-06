namespace Gooey;

/// <summary>One child of the Element a layout is on, which the layout measures and arranges.</summary>
/// <remarks><para>It exists only while the layout runs.</para></remarks>
public readonly ref struct LayoutChild
{
    /// <summary>The store that holds the child.</summary>
    private readonly ElementStore _store;

    /// <summary>The index of the child in the store.</summary>
    private readonly int _index;

    /// <summary>Creates the view of one child.</summary>
    /// <param name="store">The store.</param>
    /// <param name="index">The index of the child in the store.</param>
    internal LayoutChild(ElementStore store, int index)
    {
        _store = store;
        _index = index;
    }

    /// <summary>Gets the ID of the child within its window.</summary>
    public ElementId Id => _store.IdOf(_index);

    /// <summary>Gets the size the app gave the child, in physical pixels, where <c>0</c> on an axis means it has none there and takes its size from what it holds. A Text and a Group never have one.</summary>
    public LayoutSize OwnSize => _store.OwnSize(_index);

    /// <summary>Gets the value the child has of a layout property.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="property">The property.</param>
    /// <returns>The value the child set, or the default of the property.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="property"/> is <see langword="null"/>.</exception>
    public T Get<T>(LayoutProperty<T> property)
    {
        ArgumentNullException.ThrowIfNull(property);

        return _store.ValueAt(_index, property);
    }

    /// <summary>Gets the size the child wants, given the sizes it may have.</summary>
    /// <param name="constraints">The constraints, in physical pixels.</param>
    /// <returns>A size within <paramref name="constraints"/>.</returns>
    /// <remarks>
    /// <para>
    /// On an axis where the child has a size of its own it wants that, brought within the constraints. Elsewhere a Text
    /// wants the size of its shaped line, rounded up to whole pixels; any other Element with a layout what its layout
    /// measures; an Image the size of its picture; and any other Element nothing. The answer is kept until something
    /// changes it, so measuring a child again with the same constraints costs next to nothing.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentException">A smallest size of <paramref name="constraints"/> is negative, infinite, undefined or larger than the largest.</exception>
    /// <exception cref="InvalidOperationException">The layout of the child measured an infinite or undefined size.</exception>
    public LayoutSize Measure(LayoutConstraints constraints) => _store.Measure(_index, constraints);

    /// <summary>Gets the size the child wants from what it holds, whatever size the app gave it along one axis.</summary>
    /// <param name="constraints">The constraints, in physical pixels.</param>
    /// <param name="axis">The axis whose given size does not count: <see cref="LayoutAxis.Horizontal"/> for the width, <see cref="LayoutAxis.Vertical"/> for the height.</param>
    /// <returns>A size within <paramref name="constraints"/>.</returns>
    /// <remarks>
    /// <para>
    /// A layout asks this to learn how small a child can be without cutting off what it holds, such as the automatic
    /// smallest size of a flex item. The size it was given on the other axis still counts. The latest answer is kept until
    /// something changes it.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentException">A smallest size of <paramref name="constraints"/> is negative, infinite, undefined or larger than the largest.</exception>
    /// <exception cref="InvalidOperationException">The layout of the child measured an infinite or undefined size.</exception>
    public LayoutSize MeasureContent(LayoutConstraints constraints, LayoutAxis axis) => _store.MeasureContent(_index, constraints, axis);

    /// <summary>Places the child, which arranges its own children too if it has a layout and its size or content changed.</summary>
    /// <param name="rectangle">Where the child goes, measured from the Element the layout is on.</param>
    /// <exception cref="ArgumentException">A value of <paramref name="rectangle"/> is infinite or undefined, or a size is negative.</exception>
    /// <exception cref="InvalidOperationException">The layout of the child measured an infinite or undefined size.</exception>
    public void Arrange(LayoutRect rectangle) => _store.Arrange(_index, rectangle);
}
