namespace Gooey;

/// <summary>The rectangle a layout places a child in, in physical pixels and logical directions, measured from the Element the layout is on.</summary>
/// <param name="Start">The distance of the start edge from the start edge of the Element, which is its left edge today (ADR-0019).</param>
/// <param name="Top">The distance of the top edge below the top edge of the Element.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
public readonly record struct LayoutRect(float Start, float Top, float Width, float Height)
{
    /// <summary>Gets the width and height.</summary>
    public LayoutSize Size => new(Width, Height);
}
