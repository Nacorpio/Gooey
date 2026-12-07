namespace Gooey;

/// <summary>A color in extended sRGB, gamma-encoded as in CSS, with straight alpha (ADR-0027).</summary>
/// <param name="R">The red channel, where <c>0</c> to <c>1</c> is the sRGB range.</param>
/// <param name="G">The green channel, where <c>0</c> to <c>1</c> is the sRGB range.</param>
/// <param name="B">The blue channel, where <c>0</c> to <c>1</c> is the sRGB range.</param>
/// <param name="A">The opacity, from <c>0</c> (transparent) to <c>1</c> (opaque).</param>
/// <remarks>
/// <para>A Color is 16 bytes. Channels outside <c>0</c> to <c>1</c> hold wide-gamut colors, and every conversion keeps them: nothing is clamped.</para>
/// <para>Each <c>To…</c> method converts to one Color Space. The result has a <c>ToColor</c> method that converts back.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var teal = new Color(0.1f, 0.6f, 0.6f);
/// var lighter = teal.ToOkLch() with { L = 0.9f };
/// var color = lighter.ToColor();
/// </code>
/// </example>
public readonly record struct Color(float R, float G, float B, float A = 1f)
{
    /// <summary>Gets opaque black.</summary>
    public static Color Black => new(0f, 0f, 0f);

    /// <summary>Gets opaque white.</summary>
    public static Color White => new(1f, 1f, 1f);

    /// <summary>Converts this color to linear sRGB.</summary>
    /// <returns>The linear-light channels, with the same alpha.</returns>
    public LinearSrgb ToLinearSrgb() => new(ColorMath.Decode(R), ColorMath.Decode(G), ColorMath.Decode(B), A);

    /// <summary>Converts this color to Display P3.</summary>
    /// <returns>The gamma-encoded Display P3 channels, with the same alpha.</returns>
    public DisplayP3 ToDisplayP3()
    {
        var (r, g, b) = ColorMath.SrgbToP3(ColorMath.Decode(R), ColorMath.Decode(G), ColorMath.Decode(B));

        return new(ColorMath.Encode(r), ColorMath.Encode(g), ColorMath.Encode(b), A);
    }

    /// <summary>Converts this color to hue, saturation and lightness.</summary>
    /// <returns>The color as CSS <c>hsl()</c> defines it, with the same alpha.</returns>
    public Hsl ToHsl()
    {
        var max = MathF.Max(R, MathF.Max(G, B));
        var min = MathF.Min(R, MathF.Min(G, B));
        var delta = max - min;
        var lightness = (max + min) / 2f;
        var divisor = MathF.Min(lightness, 1f - lightness);
        var saturation = delta == 0f || divisor == 0f ? 0f : (max - lightness) / divisor;

        return new(ColorMath.RgbHue(R, G, B, max, delta), saturation, lightness, A);
    }

    /// <summary>Converts this color to hue, saturation and value.</summary>
    /// <returns>The color as hue, saturation and value, with the same alpha.</returns>
    public Hsv ToHsv()
    {
        var max = MathF.Max(R, MathF.Max(G, B));
        var delta = max - MathF.Min(R, MathF.Min(G, B));

        return new(ColorMath.RgbHue(R, G, B, max, delta), max == 0f ? 0f : delta / max, max, A);
    }

    /// <summary>Converts this color to OKLab.</summary>
    /// <returns>The color in OKLab, with the same alpha.</returns>
    public OkLab ToOkLab()
    {
        var (l, a, b) = ColorMath.LinearToOkLab(ColorMath.Decode(R), ColorMath.Decode(G), ColorMath.Decode(B));

        return new(l, a, b, A);
    }

    /// <summary>Converts this color to OKLCH.</summary>
    /// <returns>The color in OKLCH, with the same alpha. The hue of a gray is <c>0</c>.</returns>
    public OkLch ToOkLch()
    {
        var lab = ToOkLab();
        var (chroma, hue) = ColorMath.ToPolar(lab.A, lab.B);

        return new(lab.L, chroma, hue, A);
    }
}
