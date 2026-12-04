namespace Gooey.Rendering;

/// <summary>One pixel of a picture or of a rendered frame: gamma-encoded sRGB channels and alpha, which is straight unless said otherwise, each from <c>0</c> to <c>255</c>.</summary>
/// <param name="R">The red channel.</param>
/// <param name="G">The green channel.</param>
/// <param name="B">The blue channel.</param>
/// <param name="A">The opacity, where <c>255</c> is opaque.</param>
public readonly record struct Rgba32(byte R, byte G, byte B, byte A)
{
    /// <summary>Returns the pixel as a hexadecimal color, such as <c>#3366CCFF</c>.</summary>
    /// <returns>The color as <c>#RRGGBBAA</c>.</returns>
    public override string ToString() => $"#{R:X2}{G:X2}{B:X2}{A:X2}";
}
