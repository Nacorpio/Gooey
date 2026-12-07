using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Gooey;

/// <summary>Reads CSS Color 4 syntax: hex, <c>rgb()</c>, <c>hsl()</c>, <c>oklab()</c>, <c>oklch()</c> and <c>color()</c>.</summary>
internal static class CssColorParser
{
    /// <summary>The chroma that <c>100%</c> stands for in <c>oklab()</c> and <c>oklch()</c>, as CSS Color 4 defines it.</summary>
    private const double FullChroma = 0.4;

    /// <summary>The ways a component is written.</summary>
    private enum Kind
    {
        /// <summary>A plain number.</summary>
        Number,

        /// <summary>A percentage.</summary>
        Percent,

        /// <summary>An angle, already in degrees.</summary>
        Angle,

        /// <summary>The keyword <c>none</c>, which is <c>0</c>.</summary>
        None,
    }

    /// <summary>Tries to read a color.</summary>
    /// <param name="text">The text, which may have spaces around it.</param>
    /// <param name="color">The color, or <c>default</c> when the text is not a color.</param>
    /// <param name="error">A message that names the problem, or <see langword="null"/> when the text is a color.</param>
    /// <returns><see langword="true"/> when the text is a color.</returns>
    public static bool TryParse(ReadOnlySpan<char> text, out AuthoredColor color, [NotNullWhen(false)] out string? error)
    {
        color = default;
        text = text.Trim();
        if (text.IsEmpty)
        {
            error = "The text is empty, and a color is expected.";

            return false;
        }

        if (text[0] == '#')
            return TryParseHex(text[1..], out color, out error);

        var open = text.IndexOf('(');
        if (open <= 0 || text[^1] != ')')
        {
            error = $"'{text}' is not a supported color: expected a hex color such as #336699, or a function such as rgb(51 102 153). Color names are not supported.";

            return false;
        }

        var name = text[..open];
        if (name.Length > 0 && char.IsWhiteSpace(name[^1]))
        {
            error = $"There is no space between the function name '{name.Trim()}' and its bracket.";

            return false;
        }

        var body = text[(open + 1)..^1];
        if (name.Equals("rgb", StringComparison.OrdinalIgnoreCase) || name.Equals("rgba", StringComparison.OrdinalIgnoreCase))
            return TryParseRgb(body, out color, out error);

        if (name.Equals("hsl", StringComparison.OrdinalIgnoreCase) || name.Equals("hsla", StringComparison.OrdinalIgnoreCase))
            return TryParseHsl(body, out color, out error);

        if (name.Equals("oklab", StringComparison.OrdinalIgnoreCase))
            return TryParseOkLab(body, isPolar: false, out color, out error);

        if (name.Equals("oklch", StringComparison.OrdinalIgnoreCase))
            return TryParseOkLab(body, isPolar: true, out color, out error);

        if (name.Equals("color", StringComparison.OrdinalIgnoreCase))
            return TryParseColorFunction(body, out color, out error);

        error = $"The function '{name}' is not supported: rgb, rgba, hsl, hsla, oklab, oklch and color are.";

        return false;
    }

    /// <summary>Reads the digits of a hex color.</summary>
    /// <param name="digits">The text after the number sign.</param>
    /// <param name="color">The color.</param>
    /// <param name="error">The message.</param>
    /// <returns><see langword="true"/> when the digits are a color.</returns>
    private static bool TryParseHex(ReadOnlySpan<char> digits, out AuthoredColor color, [NotNullWhen(false)] out string? error)
    {
        color = default;
        if (digits.Length is not (3 or 4 or 6 or 8))
        {
            error = $"A hex color has 3, 4, 6 or 8 digits, and '#{digits}' has {digits.Length}.";

            return false;
        }

        Span<int> bytes = stackalloc int[4];
        bytes[3] = 255;
        var isShort = digits.Length <= 4;
        var count = isShort ? digits.Length : digits.Length / 2;
        for (var i = 0; i < count; i++)
        {
            var high = isShort ? HexValue(digits[i]) : HexValue(digits[2 * i]);
            var low = isShort ? high : HexValue(digits[(2 * i) + 1]);
            if (high < 0 || low < 0)
            {
                error = $"'#{digits}' is not a hex color: every character after the number sign must be a hex digit (0 to 9, a to f).";

                return false;
            }

            bytes[i] = (high * 16) + low;
        }

        color = new Color(ColorMath.ChannelOfByte(bytes[0]), ColorMath.ChannelOfByte(bytes[1]), ColorMath.ChannelOfByte(bytes[2]), ColorMath.ChannelOfByte(bytes[3]));
        error = null;

        return true;
    }

    /// <summary>Reads the arguments of <c>rgb()</c>.</summary>
    /// <param name="body">The text between the brackets.</param>
    /// <param name="color">The color.</param>
    /// <param name="error">The message.</param>
    /// <returns><see langword="true"/> when the arguments are a color.</returns>
    private static bool TryParseRgb(ReadOnlySpan<char> body, out AuthoredColor color, [NotNullWhen(false)] out string? error)
    {
        color = default;
        Span<Component> parts = stackalloc Component[3];
        if (!TryReadArguments(body, allowLegacy: true, parts, out var alphaPart, out var hasAlpha, out var isLegacy, out error))
            return false;

        if (isLegacy && !IsConsistentLegacy(parts))
        {
            error = "In the legacy syntax of rgb(), the three channels are all numbers or all percentages, and none is a keyword.";

            return false;
        }

        if (!TryChannel(parts[0], 255d, 1d, "red", out var red, out error) || !TryChannel(parts[1], 255d, 1d, "green", out var green, out error)
            || !TryChannel(parts[2], 255d, 1d, "blue", out var blue, out error) || !TryAlpha(alphaPart, hasAlpha, out var alpha, out error))
            return false;

        color = new Color(Math.Clamp(red, 0f, 1f), Math.Clamp(green, 0f, 1f), Math.Clamp(blue, 0f, 1f), alpha);

        return true;
    }

    /// <summary>Reads the arguments of <c>hsl()</c>.</summary>
    /// <param name="body">The text between the brackets.</param>
    /// <param name="color">The color.</param>
    /// <param name="error">The message.</param>
    /// <returns><see langword="true"/> when the arguments are a color.</returns>
    private static bool TryParseHsl(ReadOnlySpan<char> body, out AuthoredColor color, [NotNullWhen(false)] out string? error)
    {
        color = default;
        Span<Component> parts = stackalloc Component[3];
        if (!TryReadArguments(body, allowLegacy: true, parts, out var alphaPart, out var hasAlpha, out var isLegacy, out error))
            return false;

        if (isLegacy && (parts[0].Kind is Kind.None or Kind.Percent || parts[1].Kind != Kind.Percent || parts[2].Kind != Kind.Percent))
        {
            error = "In the legacy syntax of hsl(), the hue is a number or an angle, and the saturation and the lightness are percentages.";

            return false;
        }

        if (!TryHue(parts[0], out var hue, out error) || !TryChannel(parts[1], 100d, 1d, "saturation", out var saturation, out error)
            || !TryChannel(parts[2], 100d, 1d, "lightness", out var lightness, out error) || !TryAlpha(alphaPart, hasAlpha, out var alpha, out error))
            return false;

        color = new Hsl(hue, MathF.Max(saturation, 0f), lightness, alpha);

        return true;
    }

    /// <summary>Reads the arguments of <c>oklab()</c> or <c>oklch()</c>.</summary>
    /// <param name="body">The text between the brackets.</param>
    /// <param name="isPolar"><see langword="true"/> for <c>oklch()</c>.</param>
    /// <param name="color">The color.</param>
    /// <param name="error">The message.</param>
    /// <returns><see langword="true"/> when the arguments are a color.</returns>
    private static bool TryParseOkLab(ReadOnlySpan<char> body, bool isPolar, out AuthoredColor color, [NotNullWhen(false)] out string? error)
    {
        color = default;
        Span<Component> parts = stackalloc Component[3];
        if (!TryReadArguments(body, allowLegacy: false, parts, out var alphaPart, out var hasAlpha, out _, out error))
            return false;

        if (!TryChannel(parts[0], 1d, 1d, "lightness", out var lightness, out error) || !TryAlpha(alphaPart, hasAlpha, out var alpha, out error))
            return false;

        if (isPolar)
        {
            if (!TryChannel(parts[1], 1d, FullChroma, "chroma", out var chroma, out error) || !TryHue(parts[2], out var hue, out error))
                return false;

            color = new OkLch(MathF.Max(lightness, 0f), MathF.Max(chroma, 0f), hue, alpha);

            return true;
        }

        if (!TryChannel(parts[1], 1d, FullChroma, "a axis", out var a, out error) || !TryChannel(parts[2], 1d, FullChroma, "b axis", out var b, out error))
            return false;

        color = new OkLab(MathF.Max(lightness, 0f), a, b, alpha);

        return true;
    }

    /// <summary>Reads the arguments of <c>color()</c>.</summary>
    /// <param name="body">The text between the brackets.</param>
    /// <param name="color">The color.</param>
    /// <param name="error">The message.</param>
    /// <returns><see langword="true"/> when the arguments are a color.</returns>
    private static bool TryParseColorFunction(ReadOnlySpan<char> body, out AuthoredColor color, [NotNullWhen(false)] out string? error)
    {
        color = default;
        var pos = 0;
        SkipSpace(body, ref pos);
        var start = pos;
        while (pos < body.Length && (char.IsAsciiLetterOrDigit(body[pos]) || body[pos] == '-'))
            pos++;

        var space = body[start..pos];
        var isP3 = space.Equals("display-p3", StringComparison.OrdinalIgnoreCase);
        if (!isP3 && !space.Equals("srgb", StringComparison.OrdinalIgnoreCase))
        {
            error = space.IsEmpty
                ? "color() needs a color space first: display-p3 or srgb."
                : $"The color space '{space}' is not supported by color(): display-p3 and srgb are.";

            return false;
        }

        Span<Component> parts = stackalloc Component[3];
        if (!TryReadArguments(body[pos..], allowLegacy: false, parts, out var alphaPart, out var hasAlpha, out _, out error))
            return false;

        if (!TryChannel(parts[0], 1d, 1d, "first channel", out var first, out error) || !TryChannel(parts[1], 1d, 1d, "second channel", out var second, out error)
            || !TryChannel(parts[2], 1d, 1d, "third channel", out var third, out error) || !TryAlpha(alphaPart, hasAlpha, out var alpha, out error))
            return false;

        color = isP3 ? new DisplayP3(first, second, third, alpha) : new Color(first, second, third, alpha);

        return true;
    }

    /// <summary>Reads the three components of a function and its alpha, in the legacy syntax with commas or the modern syntax with spaces and a slash.</summary>
    /// <param name="body">The text between the brackets.</param>
    /// <param name="allowLegacy">Whether the legacy syntax is allowed.</param>
    /// <param name="parts">The three components.</param>
    /// <param name="alpha">The alpha, when there is one.</param>
    /// <param name="hasAlpha">Whether there is an alpha.</param>
    /// <param name="isLegacy">Whether the arguments use the legacy syntax.</param>
    /// <param name="error">The message.</param>
    /// <returns><see langword="true"/> when the arguments are well formed.</returns>
    private static bool TryReadArguments(ReadOnlySpan<char> body, bool allowLegacy, Span<Component> parts, out Component alpha, out bool hasAlpha, out bool isLegacy, [NotNullWhen(false)] out string? error)
    {
        alpha = default;
        hasAlpha = false;
        isLegacy = false;
        var pos = 0;
        if (!TryReadComponent(body, ref pos, out parts[0], out error))
            return false;

        var spaced = SkipSpace(body, ref pos);
        isLegacy = pos < body.Length && body[pos] == ',';
        if (isLegacy && !allowLegacy)
        {
            error = "This function has no legacy syntax with commas: separate the components with spaces and write the alpha after a slash.";

            return false;
        }

        for (var i = 1; i < parts.Length; i++)
        {
            if (isLegacy)
            {
                if (pos >= body.Length || body[pos] != ',')
                {
                    error = "The legacy syntax separates every component with a comma.";

                    return false;
                }

                pos++;
            }
            else if (!spaced)
            {
                error = pos >= body.Length ? $"The color has {i} components, and 3 are expected." : "Components are separated by spaces.";

                return false;
            }

            if (!TryReadComponent(body, ref pos, out parts[i], out error))
                return false;

            spaced = SkipSpace(body, ref pos);
        }

        if (pos >= body.Length)
        {
            error = null;

            return true;
        }

        if (body[pos] != (isLegacy ? ',' : '/'))
        {
            error = $"Unexpected '{body[pos..]}' after the three components: the alpha follows {(isLegacy ? "a comma" : "a slash")}.";

            return false;
        }

        pos++;
        if (!TryReadComponent(body, ref pos, out alpha, out error))
            return false;

        hasAlpha = true;
        if (isLegacy && alpha.Kind == Kind.None)
        {
            error = "The legacy syntax has no none keyword.";

            return false;
        }

        SkipSpace(body, ref pos);
        if (pos < body.Length)
        {
            error = $"Unexpected '{body[pos..]}' after the alpha.";

            return false;
        }

        error = null;

        return true;
    }

    /// <summary>Reads one component: a number with an optional unit, or <c>none</c>.</summary>
    /// <param name="body">The text.</param>
    /// <param name="pos">Where to read, which moves past the component.</param>
    /// <param name="component">The component.</param>
    /// <param name="error">The message.</param>
    /// <returns><see langword="true"/> when a component was read.</returns>
    private static bool TryReadComponent(ReadOnlySpan<char> body, ref int pos, out Component component, [NotNullWhen(false)] out string? error)
    {
        component = default;
        SkipSpace(body, ref pos);
        if (pos >= body.Length)
        {
            error = "A component is missing.";

            return false;
        }

        if (char.IsAsciiLetter(body[pos]))
        {
            var word = ReadWord(body, ref pos);
            if (word.Equals("none", StringComparison.OrdinalIgnoreCase))
            {
                component = new Component(0d, Kind.None);
                error = null;

                return true;
            }

            error = $"'{word}' is not a number, a percentage or none.";

            return false;
        }

        var start = pos;
        if (body[pos] is '+' or '-')
            pos++;

        var digits = 0;
        var isMalformed = false;
        while (pos < body.Length && char.IsAsciiDigit(body[pos]))
        {
            pos++;
            digits++;
        }

        if (pos < body.Length && body[pos] == '.')
        {
            pos++;
            var fraction = 0;
            while (pos < body.Length && char.IsAsciiDigit(body[pos]))
            {
                pos++;
                fraction++;
            }

            digits += fraction;
            isMalformed = fraction == 0;
        }

        if (digits == 0 || isMalformed)
        {
            error = $"Expected a number at '{body[start..]}'.";

            return false;
        }

        if (pos < body.Length && body[pos] is 'e' or 'E')
        {
            var look = pos + 1;
            if (look < body.Length && body[look] is '+' or '-')
                look++;

            if (look < body.Length && char.IsAsciiDigit(body[look]))
            {
                while (look < body.Length && char.IsAsciiDigit(body[look]))
                    look++;

                pos = look;
            }
        }

        if (!double.TryParse(body[start..pos], NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || !double.IsFinite(value))
        {
            error = $"'{body[start..pos]}' is not a number that fits.";

            return false;
        }

        var kind = Kind.Number;
        if (pos < body.Length && body[pos] == '%')
        {
            pos++;
            kind = Kind.Percent;
        }
        else if (pos < body.Length && char.IsAsciiLetter(body[pos]))
        {
            var unit = ReadWord(body, ref pos);
            kind = Kind.Angle;
            if (!TryDegreesPerUnit(unit, out var degrees))
            {
                error = $"'{unit}' is not a unit that is supported: deg, grad, rad and turn are, and so is %.";

                return false;
            }

            value *= degrees;
        }

        component = new Component(value, kind);
        error = null;

        return true;
    }

    /// <summary>Gets how many degrees an angle unit is.</summary>
    /// <param name="unit">The unit, in any case.</param>
    /// <param name="degrees">The number of degrees in one of the unit.</param>
    /// <returns><see langword="true"/> when the unit is <c>deg</c>, <c>grad</c>, <c>rad</c> or <c>turn</c>.</returns>
    private static bool TryDegreesPerUnit(ReadOnlySpan<char> unit, out double degrees)
    {
        degrees = unit switch
        {
            _ when unit.Equals("deg", StringComparison.OrdinalIgnoreCase) => 1d,
            _ when unit.Equals("grad", StringComparison.OrdinalIgnoreCase) => 0.9,
            _ when unit.Equals("rad", StringComparison.OrdinalIgnoreCase) => 180d / Math.PI,
            _ when unit.Equals("turn", StringComparison.OrdinalIgnoreCase) => 360d,
            _ => 0d,
        };

        return degrees != 0d;
    }

    /// <summary>Reads a channel that is a number, a percentage or none.</summary>
    /// <param name="component">The component.</param>
    /// <param name="numberScale">The number that a plain number is divided by.</param>
    /// <param name="percentScale">The value that <c>100%</c> stands for.</param>
    /// <param name="channel">The name of the channel, for the message.</param>
    /// <param name="value">The channel.</param>
    /// <param name="error">The message.</param>
    /// <returns><see langword="true"/> when the component can be this channel.</returns>
    private static bool TryChannel(Component component, double numberScale, double percentScale, string channel, out float value, [NotNullWhen(false)] out string? error)
    {
        value = 0f;
        error = null;
        switch (component.Kind)
        {
            case Kind.None:
                return true;
            case Kind.Number:
                value = (float)(component.Value / numberScale);

                return IsFinite(value, channel, out error);
            case Kind.Percent:
                value = (float)(component.Value * percentScale / 100d);

                return IsFinite(value, channel, out error);
            default:
                error = $"The {channel} is a number or a percentage, not an angle.";

                return false;
        }
    }

    /// <summary>Reads a hue, which is a number of degrees or an angle.</summary>
    /// <param name="component">The component.</param>
    /// <param name="value">The hue, in degrees.</param>
    /// <param name="error">The message.</param>
    /// <returns><see langword="true"/> when the component can be a hue.</returns>
    private static bool TryHue(Component component, out float value, [NotNullWhen(false)] out string? error)
    {
        value = component.Kind is Kind.Number or Kind.Angle ? (float)component.Value : 0f;
        if (component.Kind == Kind.Percent)
        {
            error = "The hue is a number of degrees or an angle, not a percentage.";

            return false;
        }

        return IsFinite(value, "hue", out error);
    }

    /// <summary>Checks that a channel did not overflow when it was read.</summary>
    /// <param name="value">The channel.</param>
    /// <param name="channel">The name of the channel, for the message.</param>
    /// <param name="error">The message.</param>
    /// <returns><see langword="true"/> when the channel is finite.</returns>
    private static bool IsFinite(float value, string channel, [NotNullWhen(false)] out string? error)
    {
        error = float.IsFinite(value) ? null : $"The {channel} is too large to hold.";

        return error is null;
    }

    /// <summary>Reads an alpha, which is clamped to 0 to 1 as CSS does.</summary>
    /// <param name="component">The component.</param>
    /// <param name="hasAlpha">Whether there is an alpha.</param>
    /// <param name="value">The alpha, which is <c>1</c> when there is none.</param>
    /// <param name="error">The message.</param>
    /// <returns><see langword="true"/> when the alpha is well formed.</returns>
    private static bool TryAlpha(Component component, bool hasAlpha, out float value, [NotNullWhen(false)] out string? error)
    {
        value = 1f;
        error = null;
        if (!hasAlpha)
            return true;

        if (!TryChannel(component, 1d, 1d, "alpha", out value, out error))
            return false;

        value = Math.Clamp(value, 0f, 1f);

        return true;
    }

    /// <summary>Gets whether the channels of the legacy syntax are all numbers or all percentages.</summary>
    /// <param name="parts">The three channels.</param>
    /// <returns><see langword="true"/> when they are consistent.</returns>
    private static bool IsConsistentLegacy(ReadOnlySpan<Component> parts) =>
        parts[0].Kind is Kind.Number or Kind.Percent && parts[1].Kind == parts[0].Kind && parts[2].Kind == parts[0].Kind;

    /// <summary>Reads a run of letters and hyphens.</summary>
    /// <param name="body">The text.</param>
    /// <param name="pos">Where to read, which moves past the word.</param>
    /// <returns>The word.</returns>
    private static ReadOnlySpan<char> ReadWord(ReadOnlySpan<char> body, ref int pos)
    {
        var start = pos;
        while (pos < body.Length && (char.IsAsciiLetter(body[pos]) || body[pos] == '-'))
            pos++;

        return body[start..pos];
    }

    /// <summary>Moves past white space.</summary>
    /// <param name="body">The text.</param>
    /// <param name="pos">Where to read, which moves past the white space.</param>
    /// <returns><see langword="true"/> when there was any.</returns>
    private static bool SkipSpace(ReadOnlySpan<char> body, ref int pos)
    {
        var start = pos;
        while (pos < body.Length && char.IsWhiteSpace(body[pos]))
            pos++;

        return pos > start;
    }

    /// <summary>Gets the value of a hex digit.</summary>
    /// <param name="digit">The character.</param>
    /// <returns>The value from 0 to 15, or <c>-1</c> when it is not a hex digit.</returns>
    private static int HexValue(char digit) => char.IsAsciiDigit(digit) ? digit - '0' : char.IsAsciiHexDigit(digit) ? char.ToLowerInvariant(digit) - 'a' + 10 : -1;

    /// <summary>One component of a function.</summary>
    /// <param name="Value">The number. An angle is in degrees.</param>
    /// <param name="Kind">How it was written.</param>
    private readonly record struct Component(double Value, Kind Kind);
}
