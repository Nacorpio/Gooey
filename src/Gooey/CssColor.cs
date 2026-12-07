using System.Diagnostics.CodeAnalysis;

namespace Gooey;

/// <summary>Reads and writes colors in CSS syntax (CSS Color 4).</summary>
/// <remarks>
/// <para>It reads hex colors of 3, 4, 6 and 8 digits, <c>rgb()</c> and <c>hsl()</c> (also as <c>rgba()</c> and <c>hsla()</c>), <c>oklab()</c>, <c>oklch()</c> and <c>color()</c> with <c>display-p3</c> or <c>srgb</c>. Both the legacy syntax with commas and the modern syntax with spaces and a slash are read where CSS has them, and the angle units <c>deg</c>, <c>grad</c>, <c>rad</c> and <c>turn</c> and the keyword <c>none</c> are too. Color names are not read.</para>
/// <para>A color is read in the space it was written in, as an <see cref="AuthoredColor"/>. Like CSS, reading clamps the channels of <c>rgb()</c> and the alpha to <c>0</c> to <c>1</c>, and a negative saturation or chroma to <c>0</c>. Reading allocates nothing for text that is a color. Text that is not one gets a message that names the problem.</para>
/// <para>Writing gives the shortest string that reads back as exactly the same channels: hex for an sRGB color whose channels are 8-bit values, <c>rgb()</c> with decimals for another one inside the gamut, <c>color(srgb …)</c> outside it, and the function of the space for the other cases. CSS has no syntax for hue, saturation and value, so an <see cref="Hsv"/> color is written as sRGB.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var written = CssColor.Parse("oklch(70% 0.1 200)");   // An OkLch case.
/// var text = CssColor.Format(written);                  // "oklch(0.7 0.1 200)"
/// var color = CssColor.ParseColor("#336699");
/// </code>
/// </example>
public static class CssColor
{
    /// <summary>Reads a color.</summary>
    /// <param name="text">The text, which may have spaces around it.</param>
    /// <returns>The color, in the space it was written in.</returns>
    /// <exception cref="FormatException"><paramref name="text"/> is not a supported color. The message names the problem.</exception>
    public static AuthoredColor Parse(ReadOnlySpan<char> text) =>
        CssColorParser.TryParse(text, out var color, out var error) ? color : throw new FormatException(error);

    /// <summary>Reads a color and converts it to <see cref="Color"/>.</summary>
    /// <param name="text">The text, which may have spaces around it.</param>
    /// <returns>The color.</returns>
    /// <exception cref="FormatException"><paramref name="text"/> is not a supported color. The message names the problem.</exception>
    public static Color ParseColor(ReadOnlySpan<char> text) => Parse(text).ToColor();

    /// <summary>Tries to read a color.</summary>
    /// <param name="text">The text, which may have spaces around it.</param>
    /// <param name="color">The color, in the space it was written in, or <see langword="default"/> when the text is not a color.</param>
    /// <returns><see langword="true"/> when the text is a supported color.</returns>
    public static bool TryParse(ReadOnlySpan<char> text, out AuthoredColor color) => CssColorParser.TryParse(text, out color, out _);

    /// <summary>Tries to read a color.</summary>
    /// <param name="text">The text, which may have spaces around it.</param>
    /// <param name="color">The color, in the space it was written in, or <see langword="default"/> when the text is not a color.</param>
    /// <param name="error">A message that names the problem, or <see langword="null"/> when the text is a color.</param>
    /// <returns><see langword="true"/> when the text is a supported color.</returns>
    public static bool TryParse(ReadOnlySpan<char> text, out AuthoredColor color, [NotNullWhen(false)] out string? error) => CssColorParser.TryParse(text, out color, out error);

    /// <summary>Writes a color as the shortest exact CSS string.</summary>
    /// <param name="color">The color.</param>
    /// <returns>The CSS string, such as <c>#369</c> or <c>oklch(0.7 0.1 200)</c>.</returns>
    /// <exception cref="InvalidOperationException"><paramref name="color"/> has no value.</exception>
    /// <exception cref="ArgumentException">A channel of <paramref name="color"/> is not finite.</exception>
    public static string Format(AuthoredColor color)
    {
        Span<char> buffer = stackalloc char[256];

        return CssColorFormatter.TryFormat(color, buffer, out var written) ? new string(buffer[..written]) : throw new InvalidOperationException("The color does not fit its buffer.");
    }

    /// <summary>Writes an sRGB color as the shortest exact CSS string.</summary>
    /// <param name="color">The color.</param>
    /// <returns>The string.</returns>
    /// <exception cref="ArgumentException">A channel of <paramref name="color"/> is not finite.</exception>
    public static string Format(Color color) => Format(new AuthoredColor(color));

    /// <summary>Tries to write a color into a span.</summary>
    /// <param name="color">The color.</param>
    /// <param name="destination">Where to write.</param>
    /// <param name="written">The number of characters written, or <c>0</c> when they do not fit.</param>
    /// <returns><see langword="true"/> when the string fits.</returns>
    /// <exception cref="InvalidOperationException"><paramref name="color"/> has no value.</exception>
    /// <exception cref="ArgumentException">A channel of <paramref name="color"/> is not finite.</exception>
    public static bool TryFormat(AuthoredColor color, Span<char> destination, out int written) => CssColorFormatter.TryFormat(color, destination, out written);
}
