namespace Gooey;

/// <summary>A color as hue, saturation and value of gamma-encoded sRGB, with straight alpha.</summary>
/// <param name="H">The hue in degrees. Any value is accepted; it wraps around at <c>360</c>.</param>
/// <param name="S">The saturation, where <c>0</c> to <c>1</c> is the sRGB range.</param>
/// <param name="V">The value, where <c>0</c> is black and <c>1</c> is the brightest color of that hue and saturation.</param>
/// <param name="Alpha">The opacity, from <c>0</c> (transparent) to <c>1</c> (opaque).</param>
/// <remarks>Colors outside the sRGB range have a saturation or value outside <c>0</c> to <c>1</c>, and convert back to the same <see cref="Color"/>. A color whose largest channel is exactly <c>0</c> but that is not gray cannot be told apart from a gray here.</remarks>
public readonly record struct Hsv(float H, float S, float V, float Alpha = 1f)
{
    /// <summary>Converts this color to a <see cref="Color"/>.</summary>
    /// <returns>The color in extended sRGB.</returns>
    public Color ToColor()
    {
        var hue = ColorMath.NormalizeHue(H) / 60f;
        var chroma = V * S;

        return new(Channel(5f, hue, chroma, V), Channel(3f, hue, chroma, V), Channel(1f, hue, chroma, V), Alpha);
    }

    /// <summary>Gets one gamma-encoded channel.</summary>
    /// <param name="n">The offset of the channel on the hue circle: <c>5</c> for red, <c>3</c> for green, <c>1</c> for blue.</param>
    /// <param name="hue">The hue in units of 60 degrees.</param>
    /// <param name="chroma">The value times the saturation.</param>
    /// <param name="value">The value.</param>
    /// <returns>The channel.</returns>
    private static float Channel(float n, float hue, float chroma, float value)
    {
        var k = (n + hue) % 6f;

        return value - (chroma * MathF.Max(0f, MathF.Min(MathF.Min(k, 4f - k), 1f)));
    }
}
