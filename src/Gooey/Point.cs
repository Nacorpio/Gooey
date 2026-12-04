namespace Gooey;

/// <summary>A point in physical pixels, placed from an origin: the top-left corner of the parent for an Element, and of the client area for a place within a window.</summary>
/// <param name="X">The distance to the right of the origin.</param>
/// <param name="Y">The distance below the origin.</param>
public readonly record struct Point(float X, float Y);
