namespace Gooey;

/// <summary>A point in a window's client area, in physical pixels from its top-left corner.</summary>
/// <param name="X">The distance from the left of the client area.</param>
/// <param name="Y">The distance from the top of the client area.</param>
public readonly record struct Point(float X, float Y);
