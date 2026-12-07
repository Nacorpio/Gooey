namespace Gooey;

/// <summary>A color as hue, saturation and lightness of gamma-encoded sRGB, with straight alpha, as CSS <c>hsl()</c> defines them.</summary>
/// <param name="H">The hue in degrees. Any value is accepted; it wraps around at <c>360</c>.</param>
/// <param name="S">The saturation, where <c>0</c> to <c>1</c> is the sRGB range.</param>
/// <param name="L">The lightness, where <c>0</c> is black and <c>1</c> is white.</param>
/// <param name="Alpha">The opacity, from <c>0</c> (transparent) to <c>1</c> (opaque).</param>
/// <remarks>Colors outside the sRGB range have a saturation or lightness outside <c>0</c> to <c>1</c>, and convert back to the same <see cref="Color"/>. A color whose lightness is exactly <c>0</c> or <c>1</c> but that is not gray cannot be told apart from a gray here.</remarks>
public readonly record struct Hsl(float H, float S, float L, float Alpha = 1f)
{
    /// <summary>Converts this color to a <see cref="Color"/>.</summary>
    /// <returns>The color in extended sRGB.</returns>
    public Color ToColor()
    {
        var hue = ColorMath.NormalizeHue(H) / 30f;
        var a = S * MathF.Min(L, 1f - L);

        return new(Channel(0f, hue, a, L), Channel(8f, hue, a, L), Channel(4f, hue, a, L), Alpha);
    }

    /// <summary>Gets one gamma-encoded channel.</summary>
    /// <param name="n">The offset of the channel on the hue circle: <c>0</c> for red, <c>8</c> for green, <c>4</c> for blue.</param>
    /// <param name="hue">The hue in units of 30 degrees.</param>
    /// <param name="a">The saturation scaled by the smaller of the lightness and its complement.</param>
    /// <param name="lightness">The lightness.</param>
    /// <returns>The channel.</returns>
    private static float Channel(float n, float hue, float a, float lightness)
    {
        var k = (n + hue) % 12f;

        return lightness - (a * MathF.Max(-1f, MathF.Min(MathF.Min(k - 3f, 9f - k), 1f)));
    }
}
