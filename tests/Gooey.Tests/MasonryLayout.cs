using Gooey;

/// <summary>A layout of the tests' own, written on the public protocol as an Extension would: columns of equal width that each child joins at the shortest.</summary>
/// <param name="Columns">The number of columns, at most <see cref="MostColumns"/>.</param>
/// <param name="Gap">The room between columns and between the children of a column, in physical pixels.</param>
public sealed record MasonryLayout(int Columns, float Gap) : ILayout
{
    /// <summary>The most columns a layout may have, few enough to keep their heights on the stack.</summary>
    public const int MostColumns = 16;

    /// <summary>The number of columns a child is wide, which each child may set.</summary>
    public static readonly LayoutProperty<int> Span = new(1);

    /// <inheritdoc/>
    public LayoutSize Measure(LayoutChildren children, LayoutConstraints constraints)
    {
        var width = constraints.MaxWidth;
        var height = Place(children, width, arranges: false);

        return new LayoutSize(width, height);
    }

    /// <inheritdoc/>
    public void Arrange(LayoutChildren children, LayoutSize size) => Place(children, size.Width, arranges: true);

    /// <summary>Walks the children into the columns.</summary>
    /// <param name="children">The children.</param>
    /// <param name="width">The width of the Element.</param>
    /// <param name="arranges">Whether to place the children, or only to find the height.</param>
    /// <returns>The height of the tallest column.</returns>
    private float Place(LayoutChildren children, float width, bool arranges)
    {
        var column = (width - (Gap * (Columns - 1))) / Columns;
        Span<float> heights = stackalloc float[MostColumns];
        heights = heights[..Columns];
        heights.Clear();
        foreach (var child in children)
        {
            var span = Math.Clamp(child.Get(Span), 1, Columns);
            var first = 0;
            var top = float.PositiveInfinity;
            for (var i = 0; i + span <= Columns; i++)
            {
                var lowest = 0f;
                foreach (var height in heights.Slice(i, span))
                    lowest = Math.Max(lowest, height);

                if (lowest < top)
                    (first, top) = (i, lowest);
            }

            var wide = (column * span) + (Gap * (span - 1));
            var size = child.Measure(new LayoutConstraints(wide, wide, 0f, float.PositiveInfinity));
            if (arranges)
                child.Arrange(new LayoutRect(first * (column + Gap), top, wide, size.Height));

            heights.Slice(first, span).Fill(top + size.Height + Gap);
        }

        var tallest = 0f;
        foreach (var height in heights)
            tallest = Math.Max(tallest, height - Gap);

        return tallest;
    }
}
