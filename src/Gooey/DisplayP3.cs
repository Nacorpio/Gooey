namespace Gooey;

/// <summary>A color in Display P3, gamma-encoded as in CSS <c>color(display-p3 …)</c>, with straight alpha.</summary>
/// <param name="R">The red channel, where <c>0</c> to <c>1</c> is the Display P3 range.</param>
/// <param name="G">The green channel, where <c>0</c> to <c>1</c> is the Display P3 range.</param>
/// <param name="B">The blue channel, where <c>0</c> to <c>1</c> is the Display P3 range.</param>
/// <param name="Alpha">The opacity, from <c>0</c> (transparent) to <c>1</c> (opaque).</param>
/// <remarks>Channels outside <c>0</c> to <c>1</c> keep colors beyond the Display P3 gamut, and convert back to the same <see cref="Color"/>.</remarks>
public readonly record struct DisplayP3(float R, float G, float B, float Alpha = 1f)
{
    /// <summary>Converts this color to a <see cref="Color"/>.</summary>
    /// <returns>The color in extended sRGB, which lies outside <c>0</c> to <c>1</c> where Display P3 is wider than sRGB.</returns>
    public Color ToColor()
    {
        var (r, g, b) = ColorMath.P3ToSrgb(ColorMath.Decode(R), ColorMath.Decode(G), ColorMath.Decode(B));

        return new(ColorMath.Encode(r), ColorMath.Encode(g), ColorMath.Encode(b), Alpha);
    }
}
