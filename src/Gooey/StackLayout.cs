namespace Gooey;

/// <summary>A layout that places children one after another along one axis.</summary>
/// <remarks>
/// <para>
/// Along its axis each child takes the size it wants, with <see cref="Gap"/> between neighbors; children that do not fit
/// run past the end. Across the axis <see cref="Alignment"/> decides. A child with a size of its own across the axis
/// keeps it, even where it is larger than the stack. A <see cref="FlowDirection.Mirrored"/> flow mirrors the result.
/// </para>
/// <para>
/// The stack wants the sum of its children and gaps along its axis, and the largest child across it. It uses only the
/// public <see cref="ILayout"/> protocol (ADR-0004).
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var panel = window.AddBox(new Rect(0f, 0f, 240f, 0f), Color.White); // As tall as its rows.
/// panel.Layout = new StackLayout { Gap = 8f };
/// panel.AddText(default, "Inbox", new Font("Segoe UI", 16f), Color.Black);
/// panel.AddBox(new Rect(0f, 0f, 0f, 1f), Color.Black);                 // A line as wide as the panel.
/// </code>
/// </example>
public sealed record StackLayout : ILayout
{
    /// <summary>Gets the axis the children follow each other along. The default is <see cref="LayoutAxis.Vertical"/>.</summary>
    public LayoutAxis Axis { get; init; } = LayoutAxis.Vertical;

    /// <summary>Gets the room between neighboring children, in physical pixels. The default is <c>0</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The property is set to a negative, infinite or undefined value.</exception>
    public float Gap
    {
        get;
        init
        {
            if (!(value >= 0f) || float.IsPositiveInfinity(value))
                throw new ArgumentOutOfRangeException(nameof(value), value, "The gap must be zero or more.");

            field = value;
        }
    }

    /// <summary>Gets where each child is placed across the axis. The default is <see cref="LayoutAlignment.Stretch"/>.</summary>
    public LayoutAlignment Alignment { get; init; } = LayoutAlignment.Stretch;

    /// <inheritdoc/>
    public LayoutSize Measure(LayoutChildren children, LayoutConstraints constraints)
    {
        var smallest = Across(new LayoutSize(constraints.MinWidth, constraints.MinHeight));
        var largest = Across(new LayoutSize(constraints.MaxWidth, constraints.MaxHeight));
        var along = 0f;
        var across = 0f;
        foreach (var child in children)
        {
            var size = child.Measure(ConstraintsOf(child, smallest, largest));
            along += Along(size);
            across = Math.Max(across, Across(size));
        }

        return SizeOf(along + (Gap * Math.Max(children.Count - 1, 0)), across);
    }

    /// <inheritdoc/>
    public void Arrange(LayoutChildren children, LayoutSize size)
    {
        var extent = Across(size);
        var offset = 0f;
        foreach (var child in children)
        {
            var wanted = child.Measure(ConstraintsOf(child, extent, extent));
            var room = extent - Across(wanted);
            var across = Alignment switch
            {
                // Half a pixel would blur the edges of a centered child.
                LayoutAlignment.Center => MathF.Floor(room / 2f),
                LayoutAlignment.End => room,
                _ => 0f,
            };

            child.Arrange(Axis == LayoutAxis.Vertical
                ? new LayoutRect(across, offset, wanted.Width, wanted.Height)
                : new LayoutRect(offset, across, wanted.Width, wanted.Height));
            offset += Along(wanted) + Gap;
        }
    }

    /// <inheritdoc/>
    public float MeasureMinimum(LayoutChildren children, LayoutAxis axis, float across)
    {
        var isAlong = (axis == LayoutAxis.Vertical) == (Axis == LayoutAxis.Vertical);
        var total = 0f;
        var largest = 0f;
        foreach (var child in children)
        {
            var own = axis == LayoutAxis.Horizontal ? child.OwnSize.Width : child.OwnSize.Height;

            // Only across a stack do its children share the extent of the stack.
            var extent = own > 0f ? own : child.MeasureMinimum(axis, isAlong ? float.PositiveInfinity : across);
            total += extent;
            largest = Math.Max(largest, extent);
        }

        return isAlong ? total + (Gap * Math.Max(children.Count - 1, 0)) : largest;
    }

    /// <summary>Gets the constraints a child is measured with.</summary>
    /// <param name="child">The child.</param>
    /// <param name="smallest">The smallest extent of the stack across its axis.</param>
    /// <param name="largest">The largest extent of the stack across its axis.</param>
    /// <returns>Constraints with no limit along the axis.</returns>
    private LayoutConstraints ConstraintsOf(LayoutChild child, float smallest, float largest)
    {
        var (min, max) = Across(child.OwnSize) > 0f ? (0f, float.PositiveInfinity)
            : Alignment == LayoutAlignment.Stretch ? (smallest, largest)
            : (0f, largest);

        return Axis == LayoutAxis.Vertical
            ? new LayoutConstraints(min, max, 0f, float.PositiveInfinity)
            : new LayoutConstraints(0f, float.PositiveInfinity, min, max);
    }

    /// <summary>Gets the extent of a size along the axis.</summary>
    /// <param name="size">The size.</param>
    /// <returns>The extent.</returns>
    private float Along(LayoutSize size) => Axis == LayoutAxis.Vertical ? size.Height : size.Width;

    /// <summary>Gets the extent of a size across the axis.</summary>
    /// <param name="size">The size.</param>
    /// <returns>The extent.</returns>
    private float Across(LayoutSize size) => Axis == LayoutAxis.Vertical ? size.Width : size.Height;

    /// <summary>Gets a size from its extents.</summary>
    /// <param name="along">The extent along the axis.</param>
    /// <param name="across">The extent across it.</param>
    /// <returns>The size.</returns>
    private LayoutSize SizeOf(float along, float across) => Axis == LayoutAxis.Vertical ? new(across, along) : new(along, across);
}
