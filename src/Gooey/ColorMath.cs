namespace Gooey;

/// <summary>The formulas behind the conversions of <see cref="Color"/>, which keep values outside <c>0</c> to <c>1</c> intact.</summary>
internal static class ColorMath
{
    /// <summary>The channel at or below which the sRGB transfer function is linear, on the encoded side.</summary>
    private const float EncodedKnee = 0.04045f;

    /// <summary>The channel at or below which the sRGB transfer function is linear, on the linear side.</summary>
    private const float LinearKnee = 0.0031308f;

    /// <summary>The smallest chroma that gives a color a meaningful hue, in OKLab units.</summary>
    private const float AchromaticChroma = 1e-5f;

    /// <summary>Gets the channel that an 8-bit value is read as, by <c>rgb()</c> and by hex colors alike.</summary>
    /// <param name="value">The value, from <c>0</c> to <c>255</c>.</param>
    /// <returns>The channel, from <c>0</c> to <c>1</c>.</returns>
    public static float ChannelOfByte(int value) => (float)(value / 255d);

    /// <summary>Converts one gamma-encoded channel to linear light, mirroring values below zero.</summary>
    /// <param name="value">The gamma-encoded channel, which may lie outside <c>0</c> to <c>1</c>.</param>
    /// <returns>The linear channel, with the same sign as <paramref name="value"/>.</returns>
    public static float Decode(float value)
    {
        var magnitude = MathF.Abs(value);
        var linear = magnitude <= EncodedKnee ? magnitude / 12.92f : MathF.Pow((magnitude + 0.055f) / 1.055f, 2.4f);

        return value < 0f ? -linear : linear;
    }

    /// <summary>Converts one linear-light channel to its gamma-encoded value, mirroring values below zero.</summary>
    /// <param name="value">The linear channel, which may lie outside <c>0</c> to <c>1</c>.</param>
    /// <returns>The gamma-encoded channel, with the same sign as <paramref name="value"/>.</returns>
    public static float Encode(float value)
    {
        var magnitude = MathF.Abs(value);
        var encoded = magnitude <= LinearKnee ? magnitude * 12.92f : (1.055f * MathF.Pow(magnitude, 1f / 2.4f)) - 0.055f;

        return value < 0f ? -encoded : encoded;
    }

    /// <summary>Converts linear sRGB to linear Display P3.</summary>
    /// <param name="r">The linear red channel.</param>
    /// <param name="g">The linear green channel.</param>
    /// <param name="b">The linear blue channel.</param>
    /// <returns>The linear Display P3 channels.</returns>
    public static (float R, float G, float B) SrgbToP3(float r, float g, float b)
    {
        var x = (0.41239080f * r) + (0.35758434f * g) + (0.18048079f * b);
        var y = (0.21263901f * r) + (0.71516868f * g) + (0.07219232f * b);
        var z = (0.01933082f * r) + (0.11919478f * g) + (0.95053215f * b);

        return (
            (2.49349691f * x) + (-0.93138362f * y) + (-0.40271078f * z),
            (-0.82948897f * x) + (1.76266406f * y) + (0.02362469f * z),
            (0.03584583f * x) + (-0.07617239f * y) + (0.95688452f * z));
    }

    /// <summary>Converts linear Display P3 to linear sRGB.</summary>
    /// <param name="r">The linear red channel.</param>
    /// <param name="g">The linear green channel.</param>
    /// <param name="b">The linear blue channel.</param>
    /// <returns>The linear sRGB channels.</returns>
    public static (float R, float G, float B) P3ToSrgb(float r, float g, float b)
    {
        var x = (0.48657095f * r) + (0.26566769f * g) + (0.19821729f * b);
        var y = (0.22897456f * r) + (0.69173852f * g) + (0.07928691f * b);
        var z = (0.04511338f * g) + (1.04394437f * b);

        return (
            (3.24096994f * x) + (-1.53738318f * y) + (-0.49861076f * z),
            (-0.96924364f * x) + (1.87596750f * y) + (0.04155506f * z),
            (0.05563008f * x) + (-0.20397696f * y) + (1.05697151f * z));
    }

    /// <summary>Converts linear sRGB to OKLab.</summary>
    /// <param name="r">The linear red channel.</param>
    /// <param name="g">The linear green channel.</param>
    /// <param name="b">The linear blue channel.</param>
    /// <returns>The lightness and the two opponent axes.</returns>
    public static (float L, float A, float B) LinearToOkLab(float r, float g, float b)
    {
        var l = MathF.Cbrt((0.4122214708f * r) + (0.5363325363f * g) + (0.0514459929f * b));
        var m = MathF.Cbrt((0.2119034982f * r) + (0.6806995451f * g) + (0.1073969566f * b));
        var s = MathF.Cbrt((0.0883024619f * r) + (0.2817188376f * g) + (0.6299787005f * b));

        return (
            (0.2104542553f * l) + (0.7936177850f * m) - (0.0040720468f * s),
            (1.9779984951f * l) - (2.4285922050f * m) + (0.4505937099f * s),
            (0.0259040371f * l) + (0.7827717662f * m) - (0.8086757660f * s));
    }

    /// <summary>Converts OKLab to linear sRGB.</summary>
    /// <param name="lightness">The lightness.</param>
    /// <param name="a">The green-red axis.</param>
    /// <param name="b">The blue-yellow axis.</param>
    /// <returns>The linear sRGB channels.</returns>
    public static (float R, float G, float B) OkLabToLinear(float lightness, float a, float b)
    {
        var l = lightness + (0.3963377774f * a) + (0.2158037573f * b);
        var m = lightness - (0.1055613458f * a) - (0.0638541728f * b);
        var s = lightness - (0.0894841775f * a) - (1.2914855480f * b);
        (l, m, s) = (l * l * l, m * m * m, s * s * s);

        return (
            (4.0767416621f * l) - (3.3077115913f * m) + (0.2309699292f * s),
            (-1.2684380046f * l) + (2.6097574011f * m) - (0.3413193965f * s),
            (-0.0041960863f * l) - (0.7034186147f * m) + (1.7076147010f * s));
    }

    /// <summary>Gets the hue of gamma-encoded channels, in degrees.</summary>
    /// <param name="r">The red channel.</param>
    /// <param name="g">The green channel.</param>
    /// <param name="b">The blue channel.</param>
    /// <param name="max">The largest channel.</param>
    /// <param name="delta">The largest channel minus the smallest.</param>
    /// <returns>The hue from <c>0</c> up to but not including <c>360</c>, or <c>0</c> when <paramref name="delta"/> is zero.</returns>
    public static float RgbHue(float r, float g, float b, float max, float delta)
    {
        if (delta == 0f)
            return 0f;

        var hue = max == r ? ((g - b) / delta) + (g < b ? 6f : 0f)
            : max == g ? ((b - r) / delta) + 2f
            : ((r - g) / delta) + 4f;

        return NormalizeHue(hue * 60f);
    }

    /// <summary>Wraps a hue into <c>0</c> up to but not including <c>360</c> degrees.</summary>
    /// <param name="degrees">The hue in degrees, of any size or sign.</param>
    /// <returns>The equivalent hue in the range.</returns>
    public static float NormalizeHue(float degrees)
    {
        var wrapped = degrees % 360f;
        if (wrapped < 0f)
            wrapped += 360f;

        return wrapped >= 360f ? 0f : wrapped;
    }

    /// <summary>Gets the chroma and hue of two OKLab axes.</summary>
    /// <param name="a">The green-red axis.</param>
    /// <param name="b">The blue-yellow axis.</param>
    /// <returns>The chroma and the hue in degrees, which is <c>0</c> for a gray.</returns>
    public static (float Chroma, float Hue) ToPolar(float a, float b)
    {
        var chroma = MathF.Sqrt((a * a) + (b * b));

        return (chroma, chroma < AchromaticChroma ? 0f : NormalizeHue(MathF.Atan2(b, a) * (180f / MathF.PI)));
    }
}
