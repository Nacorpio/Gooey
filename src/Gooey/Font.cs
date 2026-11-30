namespace Gooey;

/// <summary>The font of a Text: a family installed on the operating system, at a size.</summary>
/// <param name="Family">The family name, such as <c>Segoe UI</c>.</param>
/// <param name="Size">The em size, in physical pixels.</param>
public readonly record struct Font(string Family, float Size);
