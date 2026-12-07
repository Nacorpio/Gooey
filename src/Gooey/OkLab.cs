namespace Gooey;

/// <summary>A color in OKLab, the perceptual space of Björn Ottosson, with straight alpha.</summary>
/// <param name="L">The perceived lightness, where <c>0</c> is black and <c>1</c> is white.</param>
/// <param name="A">The green-red axis, negative toward green and positive toward red.</param>
/// <param name="B">The blue-yellow axis, negative toward blue and positive toward yellow.</param>
/// <param name="Alpha">The opacity, from <c>0</c> (transparent) to <c>1</c> (opaque).</param>
/// <remarks>Colors beyond the sRGB gamut convert back to a <see cref="Color"/> with channels outside <c>0</c> to <c>1</c>; nothing is clipped.</remarks>
public readonly record struct OkLab(float L, float A, float B, float Alpha = 1f)
{
    /// <summary>Converts this color to a <see cref="Color"/>.</summary>
    /// <returns>The color in extended sRGB.</returns>
    public Color ToColor()
    {
        var (r, g, b) = ColorMath.OkLabToLinear(L, A, B);

        return new(ColorMath.Encode(r), ColorMath.Encode(g), ColorMath.Encode(b), Alpha);
    }
}
