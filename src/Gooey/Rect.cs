namespace Gooey;

/// <summary>A rectangle in physical pixels, placed from an origin: the top-left corner of the parent for an Element, and of the client area in a draw list.</summary>
/// <param name="X">The distance of the left edge to the right of the origin.</param>
/// <param name="Y">The distance of the top edge below the origin.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
public readonly record struct Rect(float X, float Y, float Width, float Height);
