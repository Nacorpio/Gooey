namespace Gooey;

/// <summary>A rectangle in a window's client area, in physical pixels from its top-left corner.</summary>
/// <param name="X">The distance of the left edge from the left of the client area.</param>
/// <param name="Y">The distance of the top edge from the top of the client area.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
public readonly record struct Rect(float X, float Y, float Width, float Height);
