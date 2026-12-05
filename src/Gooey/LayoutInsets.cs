namespace Gooey;

/// <summary>The room along each edge of a rectangle, in physical pixels and logical directions, such as a padding or a margin.</summary>
/// <param name="Start">The room at the start edge, which a line of the flow starts at (ADR-0019).</param>
/// <param name="Top">The room at the top edge.</param>
/// <param name="End">The room at the end edge, which a line of the flow runs toward.</param>
/// <param name="Bottom">The room at the bottom edge.</param>
/// <remarks>
/// <para>The default value is no room on any edge.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var panel = new FlexLayout { Padding = new LayoutInsets(8f) };                     // 8 on every edge.
/// element.SetLayoutValue(FlexLayout.Margin, new LayoutInsets(12f, 0f, 0f, 0f));      // 12 before the Element.
/// </code>
/// </example>
public readonly record struct LayoutInsets(float Start, float Top, float End, float Bottom)
{
    /// <summary>Creates the same room on every edge.</summary>
    /// <param name="all">The room on each edge.</param>
    public LayoutInsets(float all)
        : this(all, all, all, all)
    {
    }
}
