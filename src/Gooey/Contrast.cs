namespace Gooey;

/// <summary>Computes how readable a text color is on a background color, by WCAG 2.2 and by APCA.</summary>
/// <remarks>
/// <para>Both calculations treat the colors as they display: channels outside <c>0</c> to <c>1</c> are clipped to the sRGB range, as the swap chain does. A text color with an alpha below <c>1</c> is first composited over the background in gamma-encoded sRGB, as Gooey blends everything (ADR-0027). The background is treated as opaque, so its alpha is ignored.</para>
/// <para><see cref="Wcag"/> is the standard, and what a Theme is validated with. <see cref="Apca"/> is informational: APCA is a candidate for WCAG 3 and not yet a standard, so no check should fail on it alone.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var text = CssColor.ParseColor("#767676");
/// var ratio = Contrast.Wcag(text, Color.White);   // 4.54
/// var readable = ratio.PassesAaForNormalText;     // true
/// var lc = Contrast.Apca(text, Color.White);      // 71.57, positive for dark text on a light background
/// </code>
/// </example>
public static class Contrast
{
    /// <summary>The luminance below which APCA raises black, so that it does not exaggerate the contrast of very dark colors.</summary>
    private const double ApcaBlackThreshold = 0.022;

    /// <summary>The exponent of the soft clamp that APCA applies below <see cref="ApcaBlackThreshold"/>.</summary>
    private const double ApcaBlackClamp = 1.414;

    /// <summary>The luminance difference below which APCA gives no contrast.</summary>
    private const double ApcaMinimumDifference = 0.0005;

    /// <summary>The factor that APCA scales the difference of its luminances by.</summary>
    private const double ApcaScale = 1.14;

    /// <summary>The scaled difference below which APCA gives no contrast.</summary>
    private const double ApcaLowClip = 0.1;

    /// <summary>The offset that APCA takes off the scaled difference.</summary>
    private const double ApcaLowOffset = 0.027;

    /// <summary>Gets the WCAG 2.2 contrast of a text color on a background color.</summary>
    /// <param name="text">The text color. A text color that is not opaque is composited over <paramref name="background"/>.</param>
    /// <param name="background">The background color, whose alpha is ignored.</param>
    /// <returns>The ratio and what it passes. The ratio is the same when the two colors swap places.</returns>
    public static WcagContrast Wcag(Color text, Color background)
    {
        var textLuminance = RelativeLuminance(CompositeOver(text, background));
        var backgroundLuminance = RelativeLuminance(background);
        var lighter = Math.Max(textLuminance, backgroundLuminance);
        var darker = Math.Min(textLuminance, backgroundLuminance);

        return new((lighter + 0.05) / (darker + 0.05));
    }

    /// <summary>Gets the WCAG 2.2 relative luminance of a color, which is <c>0</c> for black and <c>1</c> for white.</summary>
    /// <param name="color">The color, whose alpha is ignored and whose channels are clipped to <c>0</c> to <c>1</c>.</param>
    /// <returns>The relative luminance.</returns>
    public static double RelativeLuminance(Color color) =>
        (0.2126 * Linear(Clip(color.R))) + (0.7152 * Linear(Clip(color.G))) + (0.0722 * Linear(Clip(color.B)));

    /// <summary>Gets the APCA lightness contrast (<c>Lc</c>) of a text color on a background color, by APCA-W3 0.0.98G-4g. It is informational.</summary>
    /// <param name="text">The text color. A text color that is not opaque is composited over <paramref name="background"/>.</param>
    /// <param name="background">The background color, whose alpha is ignored.</param>
    /// <returns>The Lc value, from about <c>-108</c> to <c>106</c>: positive for dark text on a light background, negative for light text on a dark one, and <c>0</c> when the difference is too small to read. For body text Lc 75 or more is a common target. Unlike the WCAG ratio, it is not the same when the two colors swap places.</returns>
    public static double Apca(Color text, Color background)
    {
        var textLuminance = SoftClamp(ApcaLuminance(CompositeOver(text, background)));
        var backgroundLuminance = SoftClamp(ApcaLuminance(background));
        if (Math.Abs(backgroundLuminance - textLuminance) < ApcaMinimumDifference)
            return 0d;

        double contrast;
        if (backgroundLuminance > textLuminance)
        {
            contrast = (Math.Pow(backgroundLuminance, 0.56) - Math.Pow(textLuminance, 0.57)) * ApcaScale;

            return contrast < ApcaLowClip ? 0d : (contrast - ApcaLowOffset) * 100d;
        }

        contrast = (Math.Pow(backgroundLuminance, 0.65) - Math.Pow(textLuminance, 0.62)) * ApcaScale;

        return contrast > -ApcaLowClip ? 0d : (contrast + ApcaLowOffset) * 100d;
    }

    /// <summary>Composites a color over an opaque background in gamma-encoded sRGB, with both clipped to the sRGB range.</summary>
    /// <param name="color">The color on top.</param>
    /// <param name="background">The opaque color below.</param>
    /// <returns>The opaque color that shows.</returns>
    private static Color CompositeOver(Color color, Color background)
    {
        var alpha = Clip(color.A);

        return new Color(
            (Clip(color.R) * alpha) + (Clip(background.R) * (1f - alpha)),
            (Clip(color.G) * alpha) + (Clip(background.G) * (1f - alpha)),
            (Clip(color.B) * alpha) + (Clip(background.B) * (1f - alpha)));
    }

    /// <summary>Decodes a channel with the piecewise sRGB curve, in double precision, because a ratio is compared with a threshold exactly.</summary>
    /// <param name="channel">The channel from <c>0</c> to <c>1</c>.</param>
    /// <returns>The linear-light channel.</returns>
    private static double Linear(float channel) => channel <= 0.04045f ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);

    /// <summary>Gets the luminance that APCA uses, which decodes with a plain power of 2.4 and not the piecewise sRGB curve.</summary>
    /// <param name="color">The opaque color.</param>
    /// <returns>The luminance from <c>0</c> to <c>1</c>.</returns>
    private static double ApcaLuminance(Color color) =>
        (0.2126729 * Math.Pow(Clip(color.R), 2.4)) + (0.7151522 * Math.Pow(Clip(color.G), 2.4)) + (0.0721750 * Math.Pow(Clip(color.B), 2.4));

    /// <summary>Raises a very dark luminance, as APCA does.</summary>
    /// <param name="luminance">The luminance.</param>
    /// <returns>The luminance, unchanged at or above <see cref="ApcaBlackThreshold"/>.</returns>
    private static double SoftClamp(double luminance) =>
        luminance >= ApcaBlackThreshold ? luminance : luminance + Math.Pow(ApcaBlackThreshold - luminance, ApcaBlackClamp);

    /// <summary>Clips a channel to the sRGB range, as the swap chain does, and reads a NaN as <c>0</c>.</summary>
    /// <param name="channel">The channel.</param>
    /// <returns>The channel from <c>0</c> to <c>1</c>.</returns>
    private static float Clip(float channel) => float.IsNaN(channel) ? 0f : Math.Clamp(channel, 0f, 1f);
}
