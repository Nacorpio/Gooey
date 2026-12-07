namespace Gooey;

/// <summary>A color in OKLCH, the polar form of <see cref="OkLab"/> that CSS <c>oklch()</c> uses, with straight alpha.</summary>
/// <param name="L">The perceived lightness, where <c>0</c> is black and <c>1</c> is white.</param>
/// <param name="C">The chroma, which is <c>0</c> for a gray.</param>
/// <param name="H">The hue in degrees. Any value is accepted; it wraps around at <c>360</c>.</param>
/// <param name="Alpha">The opacity, from <c>0</c> (transparent) to <c>1</c> (opaque).</param>
/// <remarks>Colors beyond the sRGB gamut convert back to a <see cref="Color"/> with channels outside <c>0</c> to <c>1</c>; nothing is clipped. The hue of a gray is <c>0</c>.</remarks>
public readonly record struct OkLch(float L, float C, float H, float Alpha = 1f)
{
    /// <summary>Converts this color to a <see cref="Color"/>.</summary>
    /// <returns>The color in extended sRGB.</returns>
    public Color ToColor()
    {
        var radians = H * (MathF.PI / 180f);

        return new OkLab(L, C * MathF.Cos(radians), C * MathF.Sin(radians), Alpha).ToColor();
    }
}
