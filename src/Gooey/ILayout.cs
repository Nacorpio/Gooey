namespace Gooey;

/// <summary>The measure-and-arrange protocol: decides how large an Element with children wants to be, and where each child goes.</summary>
/// <remarks>
/// <para>
/// Give an Element a layout with <see cref="Element.Layout"/>, or the window with <see cref="Window.Layout"/>. The layout
/// then places the children of that Element, and the positions they were given are ignored while it does. Built-in
/// layouts such as <see cref="StackLayout"/> use only this protocol (ADR-0004), so an app or an Extension writes layouts
/// with the same power.
/// </para>
/// <para>
/// All coordinates are logical: <c>Start</c> is measured from the edge a line of the flow starts at (ADR-0019), and every
/// rectangle is measured from the Element the layout is on (ADR-0028). A layout is written the same for every
/// <see cref="FlowDirection"/>: the framework mirrors what it places.
/// </para>
/// <para>
/// A layout is asked only when something that can change its answer changed: its children, their sizes or layout values,
/// the layout itself, or the constraints. What was measured is kept until then. A layout whose answer depends on
/// something else, such as a field of its own, tells the framework with <see cref="Element.InvalidateLayout"/>. Make
/// layouts immutable where you can, such as a <see langword="record"/>: assigning an equal one changes nothing.
/// </para>
/// <para>
/// While a layout runs, it can read, measure and arrange its children; changing the window throws. To keep a frame that
/// lays out free of allocations, allocate nothing in either method.
/// </para>
/// </remarks>
/// <example>
/// A layout that puts its children on top of each other, centered:
/// <code language="csharp">
/// public sealed record CenterLayout : ILayout
/// {
///     public LayoutSize Measure(LayoutChildren children, LayoutConstraints constraints)
///     {
///         var width = 0f;
///         var height = 0f;
///         foreach (var child in children)
///         {
///             var size = child.Measure(constraints.Loosen());
///             width = MathF.Max(width, size.Width);
///             height = MathF.Max(height, size.Height);
///         }
///
///         return new(width, height);
///     }
///
///     public void Arrange(LayoutChildren children, LayoutSize size)
///     {
///         foreach (var child in children)
///         {
///             var wanted = child.Measure(LayoutConstraints.Loose(size));
///             child.Arrange(new((size.Width - wanted.Width) / 2f, (size.Height - wanted.Height) / 2f, wanted.Width, wanted.Height));
///         }
///     }
/// }
/// </code>
/// </example>
public interface ILayout
{
    /// <summary>Gets the size the Element wants, given the sizes it may have.</summary>
    /// <param name="children">The children of the Element, in tree order.</param>
    /// <param name="constraints">The smallest and largest size the Element may have, in physical pixels; an axis may be unbounded.</param>
    /// <returns>The size, with finite values. The framework brings it within <paramref name="constraints"/>.</returns>
    /// <remarks>
    /// <para>
    /// The framework does not ask when the constraints leave only one size, such as for an Element with a size of its own
    /// on both axes, so <see cref="Arrange"/> must not rely on this method having run.
    /// </para>
    /// </remarks>
    public LayoutSize Measure(LayoutChildren children, LayoutConstraints constraints);

    /// <summary>Places the children within the Element, once its size is decided.</summary>
    /// <param name="children">The children of the Element, in tree order.</param>
    /// <param name="size">The size of the Element, in physical pixels, which may differ from what <see cref="Measure"/> returned.</param>
    /// <remarks>
    /// <para>Call <see cref="LayoutChild.Arrange"/> once for every child. A child left out keeps the rectangle it had.</para>
    /// </remarks>
    public void Arrange(LayoutChildren children, LayoutSize size);

    /// <summary>Gets the room the layout keeps inside the edges of the Element, which a layout above never takes from the Element. The default is none.</summary>
    public LayoutInsets Padding => default;

    /// <summary>Gets the smallest width or height the content of the Element can take without overflowing.</summary>
    /// <param name="children">The children of the Element, in tree order.</param>
    /// <param name="axis">The axis asked about: <see cref="LayoutAxis.Horizontal"/> for the width, and <see cref="LayoutAxis.Vertical"/> for the height.</param>
    /// <param name="across">The extent of the Element on the other axis, in physical pixels, or <see cref="float.PositiveInfinity"/> when it is not decided.</param>
    /// <returns>The extent along <paramref name="axis"/>, zero or more, <see cref="Padding"/> included.</returns>
    /// <remarks>
    /// <para>
    /// A layout above asks, through <see cref="LayoutChild.MeasureMinimum"/>, before it shrinks the Element, as
    /// <c>min-width: auto</c> does in CSS. The size the Element was given on <paramref name="axis"/> plays no part.
    /// </para>
    /// <para>
    /// By default it is what <see cref="Measure"/> returns with no limit along <paramref name="axis"/>, and <c>0</c>
    /// where that is infinite. Implement it when the content can take less than it wants, such as by wrapping.
    /// </para>
    /// </remarks>
    public float MeasureMinimum(LayoutChildren children, LayoutAxis axis, float across)
    {
        var width = float.IsPositiveInfinity(across) ? 0f : across;
        var size = Measure(children, axis == LayoutAxis.Horizontal
            ? new LayoutConstraints(0f, float.PositiveInfinity, 0f, across)
            : new LayoutConstraints(width, across, 0f, float.PositiveInfinity));
        var extent = axis == LayoutAxis.Horizontal ? size.Width : size.Height;

        return float.IsFinite(extent) ? extent : 0f;
    }
}
