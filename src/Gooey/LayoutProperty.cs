namespace Gooey;

/// <summary>A value an Element sets for the layout of its parent, such as the number of columns it spans.</summary>
/// <typeparam name="T">The type of the value. Setting a value compares it with the one the Element has.</typeparam>
/// <param name="defaultValue">The value of an Element that set none.</param>
/// <remarks>
/// <para>
/// A layout declares each value it reads as one static property, sets it with <see cref="Element.SetLayoutValue"/> and
/// reads it with <see cref="LayoutChild.Get"/>. The window stores the values of each property in an array of their own,
/// so reading one allocates nothing and boxes nothing (ADR-0003).
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// public sealed record MasonryLayout(int Columns) : ILayout
/// {
///     public static readonly LayoutProperty&lt;int&gt; Span = new(1);
///     // Measure and Arrange read child.Get(Span).
/// }
///
/// element.SetLayoutValue(MasonryLayout.Span, 2);
/// </code>
/// </example>
public sealed class LayoutProperty<T>(T defaultValue)
{
    /// <summary>Gets the value of an Element that set none.</summary>
    public T DefaultValue => defaultValue;

    /// <summary>Gets the place of the property among all layout properties of the process.</summary>
    internal int Slot { get; } = LayoutSlots.Take();
}
