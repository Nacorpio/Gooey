using System.Globalization;

namespace Gooey;

/// <summary>Writes the shortest CSS string that reads back as exactly the same channels.</summary>
internal static class CssColorFormatter
{
    /// <summary>The format strings of a number with a count of decimals, so that writing a number allocates nothing.</summary>
    private static readonly string[] _decimals = [.. Enumerable.Range(0, 25).Select(static digits => "F" + digits)];

    /// <summary>The format string of a number with 17 significant digits, which reads back as exactly the same <see cref="double"/>.</summary>
    private const string Exact = "G17";

    /// <summary>Writes a color.</summary>
    /// <param name="color">The color.</param>
    /// <param name="destination">Where to write.</param>
    /// <param name="written">The number of characters written.</param>
    /// <returns><see langword="true"/> when the string fits.</returns>
    /// <exception cref="ArgumentException">A channel is not finite.</exception>
    public static bool TryFormat(AuthoredColor color, Span<char> destination, out int written)
    {
        var writer = new Writer(destination);
        switch (color.Space)
        {
            case ColorSpace.Srgb:
                color.TryGetValue(out Color srgb);
                WriteSrgb(ref writer, srgb);
                break;
            case ColorSpace.Hsv:
                // CSS has no syntax for hue, saturation and value, so the color is written as sRGB.
                WriteSrgb(ref writer, color.ToColor());
                break;
            case ColorSpace.DisplayP3:
                color.TryGetValue(out DisplayP3 p3);
                writer.Write("color(display-p3 ");
                Triple(ref writer, p3.R, p3.G, p3.B, 1d, 1d, 1d, string.Empty);
                Alpha(ref writer, p3.Alpha);
                break;
            case ColorSpace.Hsl:
                color.TryGetValue(out Hsl hsl);
                writer.Write("hsl(");
                Triple(ref writer, hsl.H, hsl.S, hsl.L, 1d, 100d, 100d, "%");
                Alpha(ref writer, hsl.Alpha);
                break;
            case ColorSpace.OkLab:
                color.TryGetValue(out OkLab lab);
                writer.Write("oklab(");
                Triple(ref writer, lab.L, lab.A, lab.B, 1d, 1d, 1d, string.Empty);
                Alpha(ref writer, lab.Alpha);
                break;
            case ColorSpace.OkLch:
                color.TryGetValue(out OkLch lch);
                writer.Write("oklch(");
                Triple(ref writer, lch.L, lch.C, lch.H, 1d, 1d, 1d, string.Empty);
                Alpha(ref writer, lch.Alpha);
                break;
            default:
                throw new InvalidOperationException("The Authored Color has no value.");
        }

        written = writer.Length;

        return writer.Fits;
    }

    /// <summary>Writes an sRGB color: hex when that is exact, otherwise <c>rgb()</c> for a color inside the gamut and <c>color(srgb …)</c> for one outside it.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="color">The color.</param>
    private static void WriteSrgb(ref Writer writer, Color color)
    {
        if (TryHex(color.R, out var red) && TryHex(color.G, out var green) && TryHex(color.B, out var blue) && TryHex(color.A, out var alpha))
        {
            var hasAlpha = color.A != 1f;
            var isShort = red % 17 == 0 && green % 17 == 0 && blue % 17 == 0 && (!hasAlpha || alpha % 17 == 0);
            writer.Write('#');
            Digits(ref writer, red, isShort);
            Digits(ref writer, green, isShort);
            Digits(ref writer, blue, isShort);
            if (hasAlpha)
                Digits(ref writer, alpha, isShort);

            return;
        }

        var isInside = color.R is >= 0f and <= 1f && color.G is >= 0f and <= 1f && color.B is >= 0f and <= 1f;
        if (isInside)
        {
            writer.Write("rgb(");
            Triple(ref writer, color.R, color.G, color.B, 255d, 255d, 255d, string.Empty);
        }
        else
        {
            writer.Write("color(srgb ");
            Triple(ref writer, color.R, color.G, color.B, 1d, 1d, 1d, string.Empty);
        }

        Alpha(ref writer, color.A);
    }

    /// <summary>Writes three channels separated by spaces, each with the suffix that follows it, for the part of a function before its alpha.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="first">The first channel.</param>
    /// <param name="second">The second channel.</param>
    /// <param name="third">The third channel.</param>
    /// <param name="firstScale">What the first channel is multiplied by when it is written.</param>
    /// <param name="secondScale">What the second channel is multiplied by when it is written.</param>
    /// <param name="thirdScale">What the third channel is multiplied by when it is written.</param>
    /// <param name="suffix">What follows the second and third channel, which is <c>%</c> for a percentage.</param>
    private static void Triple(ref Writer writer, float first, float second, float third, double firstScale, double secondScale, double thirdScale, string suffix)
    {
        // Only hsl() writes percentages, and only for its second and third channel.
        Number(ref writer, first, firstScale);
        writer.Write(' ');
        Number(ref writer, second, secondScale);
        writer.Write(suffix);
        writer.Write(' ');
        Number(ref writer, third, thirdScale);
        writer.Write(suffix);
    }

    /// <summary>Writes the alpha when it is not <c>1</c>, and the closing bracket.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="alpha">The alpha.</param>
    private static void Alpha(ref Writer writer, float alpha)
    {
        if (alpha != 1f)
        {
            writer.Write(" / ");
            Number(ref writer, alpha, 1d);
        }

        writer.Write(')');
    }

    /// <summary>Writes a channel with the fewest digits that read back as the same <see cref="float"/>.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="value">The channel.</param>
    /// <param name="scale">What the channel is multiplied by when it is written, and divided by when it is read.</param>
    /// <exception cref="ArgumentException"><paramref name="value"/> is not finite.</exception>
    private static void Number(ref Writer writer, float value, double scale)
    {
        if (!float.IsFinite(value))
            throw new ArgumentException("A channel of a color is not finite, and CSS has no syntax for it.");

        var scaled = (double)value * scale;
        Span<char> text = stackalloc char[400];

        // Fixed notation with the fewest decimals comes first, so that 210 is not written as 2.1E+02.
        for (var decimals = 0; decimals < _decimals.Length; decimals++)
        {
            if (scaled.TryFormat(text, out var length, _decimals[decimals], CultureInfo.InvariantCulture) && ReadsBack(text[..length], scale, value))
            {
                writer.Write(text[..length]);

                return;
            }
        }

        scaled.TryFormat(text, out var exactLength, Exact, CultureInfo.InvariantCulture);
        writer.Write(text[..exactLength]);
    }

    /// <summary>Gets whether a written number is read back as a channel, with the arithmetic of the parser.</summary>
    /// <param name="text">The written number.</param>
    /// <param name="scale">What a number is divided by when it is read.</param>
    /// <param name="value">The channel.</param>
    /// <returns><see langword="true"/> when it reads back as exactly <paramref name="value"/>.</returns>
    private static bool ReadsBack(ReadOnlySpan<char> text, double scale, float value) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && (float)(number / scale) == value;

    /// <summary>Gets whether a channel is exactly an 8-bit value, as <c>rgb()</c> and hex both read it.</summary>
    /// <param name="channel">The channel.</param>
    /// <param name="value">The 8-bit value.</param>
    /// <returns><see langword="true"/> when <paramref name="channel"/> is exactly <paramref name="value"/> / 255.</returns>
    private static bool TryHex(float channel, out int value)
    {
        value = float.IsFinite(channel) ? (int)MathF.Round(channel * 255f) : -1;

        return value is >= 0 and <= 255 && ColorMath.ChannelOfByte(value) == channel;
    }

    /// <summary>Writes an 8-bit value as two hex digits, or one when every digit of the color repeats.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="value">The value.</param>
    /// <param name="isShort">Whether to write one digit.</param>
    private static void Digits(ref Writer writer, int value, bool isShort)
    {
        const string Hex = "0123456789abcdef";
        writer.Write(Hex[value >> 4]);
        if (!isShort)
            writer.Write(Hex[value & 15]);
    }

    /// <summary>Writes characters into a span, and remembers when they did not fit.</summary>
    private ref struct Writer
    {
        /// <summary>Where to write.</summary>
        private readonly Span<char> _destination;

        /// <summary>The number of characters that would have been written.</summary>
        private int _length;

        /// <summary>Creates a writer over a span.</summary>
        /// <param name="destination">Where to write.</param>
        public Writer(Span<char> destination) => _destination = destination;

        /// <summary>Gets the number of characters written.</summary>
        public readonly int Length => Fits ? _length : 0;

        /// <summary>Gets whether everything written so far fitted.</summary>
        public readonly bool Fits => _length <= _destination.Length;

        /// <summary>Writes a character.</summary>
        /// <param name="value">The character.</param>
        public void Write(char value)
        {
            if (_length < _destination.Length)
                _destination[_length] = value;

            _length++;
        }

        /// <summary>Writes text.</summary>
        /// <param name="value">The text.</param>
        public void Write(scoped ReadOnlySpan<char> value)
        {
            if (_length + value.Length <= _destination.Length)
                value.CopyTo(_destination[_length..]);

            _length += value.Length;
        }
    }
}
