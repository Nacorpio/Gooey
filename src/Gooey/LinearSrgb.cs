namespace Gooey;

/// <summary>A color in sRGB with linear light, before gamma encoding, with straight alpha.</summary>
/// <param name="R">The red channel, where <c>0</c> to <c>1</c> is the sRGB range.</param>
/// <param name="G">The green channel, where <c>0</c> to <c>1</c> is the sRGB range.</param>
/// <param name="B">The blue channel, where <c>0</c> to <c>1</c> is the sRGB range.</param>
/// <param name="Alpha">The opacity, from <c>0</c> (transparent) to <c>1</c> (opaque).</param>
/// <remarks>Channels outside <c>0</c> to <c>1</c> keep wide-gamut colors, and convert back to the same <see cref="Color"/>.</remarks>
public readonly record struct LinearSrgb(float R, float G, float B, float Alpha = 1f)
{
    /// <summary>Converts this color to a <see cref="Color"/>.</summary>
    /// <returns>The gamma-encoded color, with the same alpha.</returns>
    public Color ToColor() => new(ColorMath.Encode(R), ColorMath.Encode(G), ColorMath.Encode(B), Alpha);
}
