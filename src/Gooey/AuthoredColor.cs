using System.Runtime.CompilerServices;

namespace Gooey;

/// <summary>A color together with the Color Space it was written in, such as <c>oklch(70% 0.1 200)</c>.</summary>
/// <remarks>
/// <para>A <see cref="Color"/> is the canonical value that Elements and Styles store and the renderer draws. An Authored Color is for what an author wrote: it converts to a <see cref="Color"/> with <see cref="ToColor"/> and keeps its space, so the parser, the formatter and the Color Picker do not lose it.</para>
/// <para>It is a union of <see cref="Color"/>, <see cref="DisplayP3"/>, <see cref="Hsl"/>, <see cref="Hsv"/>, <see cref="OkLab"/> and <see cref="OkLch"/>, written by hand with the non-boxing access pattern: creating one and reading it allocates nothing, and a <see langword="switch"/> over it is checked for exhaustiveness. A case keeps the numeric units of its type. <c>default</c> has no case, and <see cref="HasValue"/> is <see langword="false"/> for it.</para>
/// <para>Equality is structural: the same case with the same channels. Use <see cref="IsSameColorAs"/> to ask whether two values are the same color. Nothing here clamps or maps into a gamut, so channels outside <c>0</c> to <c>1</c> survive.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// AuthoredColor written = new OkLch(0.7f, 0.1f, 200f);
///
/// var color = written.ToColor();
/// var asHsl = written.ConvertTo(ColorSpace.Hsl);
///
/// var name = written switch
/// {
///     Color => "sRGB",
///     DisplayP3 => "Display P3",
///     Hsl => "HSL",
///     Hsv => "HSV",
///     OkLab => "OKLab",
///     OkLch => "OKLCH",
///     null => "none",
/// };
/// </code>
/// </example>
[Union]
public readonly struct AuthoredColor : IUnion, IEquatable<AuthoredColor>
{
    /// <summary>The largest difference of a channel of <see cref="Color"/> that <see cref="IsSameColorAs"/> still accepts.</summary>
    public const float SameColorTolerance = 1e-4f;

    /// <summary>The case, which is one more than its <see cref="ColorSpace"/>, or <c>0</c> for no case.</summary>
    private readonly byte _tag;

    /// <summary>The first channel of the case.</summary>
    private readonly float _first;

    /// <summary>The second channel of the case.</summary>
    private readonly float _second;

    /// <summary>The third channel of the case.</summary>
    private readonly float _third;

    /// <summary>The opacity, which every case has as its fourth channel.</summary>
    private readonly float _alpha;

    /// <summary>Creates an Authored Color of a case from its channels.</summary>
    /// <param name="tag">The case.</param>
    /// <param name="first">The first channel.</param>
    /// <param name="second">The second channel.</param>
    /// <param name="third">The third channel.</param>
    /// <param name="alpha">The opacity.</param>
    private AuthoredColor(byte tag, float first, float second, float third, float alpha) => (_tag, _first, _second, _third, _alpha) = (tag, first, second, third, alpha);

    /// <summary>Creates an Authored Color written in sRGB.</summary>
    /// <param name="value">The color.</param>
    public AuthoredColor(Color value) => (_tag, _first, _second, _third, _alpha) = (Tag(ColorSpace.Srgb), value.R, value.G, value.B, value.A);

    /// <summary>Creates an Authored Color written in Display P3.</summary>
    /// <param name="value">The color.</param>
    public AuthoredColor(DisplayP3 value) => (_tag, _first, _second, _third, _alpha) = (Tag(ColorSpace.DisplayP3), value.R, value.G, value.B, value.Alpha);

    /// <summary>Creates an Authored Color written as hue, saturation and lightness.</summary>
    /// <param name="value">The color.</param>
    public AuthoredColor(Hsl value) => (_tag, _first, _second, _third, _alpha) = (Tag(ColorSpace.Hsl), value.H, value.S, value.L, value.Alpha);

    /// <summary>Creates an Authored Color written as hue, saturation and value.</summary>
    /// <param name="value">The color.</param>
    public AuthoredColor(Hsv value) => (_tag, _first, _second, _third, _alpha) = (Tag(ColorSpace.Hsv), value.H, value.S, value.V, value.Alpha);

    /// <summary>Creates an Authored Color written in OKLab.</summary>
    /// <param name="value">The color.</param>
    public AuthoredColor(OkLab value) => (_tag, _first, _second, _third, _alpha) = (Tag(ColorSpace.OkLab), value.L, value.A, value.B, value.Alpha);

    /// <summary>Creates an Authored Color written in OKLCH.</summary>
    /// <param name="value">The color.</param>
    public AuthoredColor(OkLch value) => (_tag, _first, _second, _third, _alpha) = (Tag(ColorSpace.OkLch), value.L, value.C, value.H, value.Alpha);

    /// <summary>Gets whether this has a case. It is <see langword="false"/> for <c>default</c>.</summary>
    public bool HasValue => _tag != 0;

    /// <summary>Gets the Color Space this is written in, or <see langword="null"/> when <see cref="HasValue"/> is <see langword="false"/>.</summary>
    public ColorSpace? Space => _tag == 0 ? null : (ColorSpace)(_tag - 1);

    /// <summary>Gets the case as an object, which boxes it, or <see langword="null"/> when <see cref="HasValue"/> is <see langword="false"/>. Prefer <see langword="switch"/> or <c>TryGetValue</c>.</summary>
    public object? Value => Space switch
    {
        ColorSpace.Srgb => new Color(_first, _second, _third, _alpha),
        ColorSpace.DisplayP3 => new DisplayP3(_first, _second, _third, _alpha),
        ColorSpace.Hsl => new Hsl(_first, _second, _third, _alpha),
        ColorSpace.Hsv => new Hsv(_first, _second, _third, _alpha),
        ColorSpace.OkLab => new OkLab(_first, _second, _third, _alpha),
        ColorSpace.OkLch => new OkLch(_first, _second, _third, _alpha),
        _ => null,
    };

    /// <summary>Converts a color written in sRGB.</summary>
    /// <param name="value">The color.</param>
    public static implicit operator AuthoredColor(Color value) => new(value);

    /// <summary>Converts a color written in Display P3.</summary>
    /// <param name="value">The color.</param>
    public static implicit operator AuthoredColor(DisplayP3 value) => new(value);

    /// <summary>Converts a color written as hue, saturation and lightness.</summary>
    /// <param name="value">The color.</param>
    public static implicit operator AuthoredColor(Hsl value) => new(value);

    /// <summary>Converts a color written as hue, saturation and value.</summary>
    /// <param name="value">The color.</param>
    public static implicit operator AuthoredColor(Hsv value) => new(value);

    /// <summary>Converts a color written in OKLab.</summary>
    /// <param name="value">The color.</param>
    public static implicit operator AuthoredColor(OkLab value) => new(value);

    /// <summary>Converts a color written in OKLCH.</summary>
    /// <param name="value">The color.</param>
    public static implicit operator AuthoredColor(OkLch value) => new(value);

    /// <summary>Gets whether two values are written in the same space with the same channels.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns><see langword="true"/> when they are equal.</returns>
    public static bool operator ==(AuthoredColor left, AuthoredColor right) => left.Equals(right);

    /// <summary>Gets whether two values differ in their space or in a channel.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns><see langword="true"/> when they are not equal.</returns>
    public static bool operator !=(AuthoredColor left, AuthoredColor right) => !left.Equals(right);

    /// <summary>Gets this as a case.</summary>
    /// <param name="value">The case, which is <c>default</c> when this is written in another space.</param>
    /// <returns><see langword="true"/> when this is written in sRGB.</returns>
    public bool TryGetValue(out Color value)
    {
        value = new(_first, _second, _third, _alpha);

        return _tag == Tag(ColorSpace.Srgb);
    }

    /// <summary>Gets this as a case.</summary>
    /// <param name="value">The case, which is <c>default</c> when this is written in another space.</param>
    /// <returns><see langword="true"/> when this is written in Display P3.</returns>
    public bool TryGetValue(out DisplayP3 value)
    {
        value = new(_first, _second, _third, _alpha);

        return _tag == Tag(ColorSpace.DisplayP3);
    }

    /// <summary>Gets this as a case.</summary>
    /// <param name="value">The case, which is <c>default</c> when this is written in another space.</param>
    /// <returns><see langword="true"/> when this is written as hue, saturation and lightness.</returns>
    public bool TryGetValue(out Hsl value)
    {
        value = new(_first, _second, _third, _alpha);

        return _tag == Tag(ColorSpace.Hsl);
    }

    /// <summary>Gets this as a case.</summary>
    /// <param name="value">The case, which is <c>default</c> when this is written in another space.</param>
    /// <returns><see langword="true"/> when this is written as hue, saturation and value.</returns>
    public bool TryGetValue(out Hsv value)
    {
        value = new(_first, _second, _third, _alpha);

        return _tag == Tag(ColorSpace.Hsv);
    }

    /// <summary>Gets this as a case.</summary>
    /// <param name="value">The case, which is <c>default</c> when this is written in another space.</param>
    /// <returns><see langword="true"/> when this is written in OKLab.</returns>
    public bool TryGetValue(out OkLab value)
    {
        value = new(_first, _second, _third, _alpha);

        return _tag == Tag(ColorSpace.OkLab);
    }

    /// <summary>Gets this as a case.</summary>
    /// <param name="value">The case, which is <c>default</c> when this is written in another space.</param>
    /// <returns><see langword="true"/> when this is written in OKLCH.</returns>
    public bool TryGetValue(out OkLch value)
    {
        value = new(_first, _second, _third, _alpha);

        return _tag == Tag(ColorSpace.OkLch);
    }

    /// <summary>Converts this to the canonical <see cref="Color"/>. Channels outside <c>0</c> to <c>1</c> are kept.</summary>
    /// <returns>The color.</returns>
    /// <exception cref="InvalidOperationException"><see cref="HasValue"/> is <see langword="false"/>.</exception>
    public Color ToColor() => Space switch
    {
        ColorSpace.Srgb => new Color(_first, _second, _third, _alpha),
        ColorSpace.DisplayP3 => new DisplayP3(_first, _second, _third, _alpha).ToColor(),
        ColorSpace.Hsl => new Hsl(_first, _second, _third, _alpha).ToColor(),
        ColorSpace.Hsv => new Hsv(_first, _second, _third, _alpha).ToColor(),
        ColorSpace.OkLab => new OkLab(_first, _second, _third, _alpha).ToColor(),
        ColorSpace.OkLch => new OkLch(_first, _second, _third, _alpha).ToColor(),
        _ => throw new InvalidOperationException("The Authored Color has no value."),
    };

    /// <summary>Writes this color in another Color Space, through <see cref="Color"/>. Nothing is clamped or mapped into a gamut.</summary>
    /// <param name="space">The space to write it in.</param>
    /// <returns>The same color in <paramref name="space"/>, or this when it is already written in it.</returns>
    /// <exception cref="InvalidOperationException"><see cref="HasValue"/> is <see langword="false"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="space"/> is not a value of <see cref="ColorSpace"/>.</exception>
    public AuthoredColor ConvertTo(ColorSpace space)
    {
        if (Space == space)
            return this;

        var color = ToColor();

        return space switch
        {
            ColorSpace.Srgb => color,
            ColorSpace.DisplayP3 => color.ToDisplayP3(),
            ColorSpace.Hsl => color.ToHsl(),
            ColorSpace.Hsv => color.ToHsv(),
            ColorSpace.OkLab => color.ToOkLab(),
            ColorSpace.OkLch => color.ToOkLch(),
            _ => throw new ArgumentOutOfRangeException(nameof(space), space, "The value is not a Color Space."),
        };
    }

    /// <summary>Gets one channel of the case this holds, in the units of its type.</summary>
    /// <param name="index">The channel: <c>0</c>, <c>1</c> and <c>2</c> are the case's three color channels in the order of its constructor, and <c>3</c> is the opacity.</param>
    /// <returns>The channel.</returns>
    /// <exception cref="InvalidOperationException"><see cref="HasValue"/> is <see langword="false"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is not from <c>0</c> to <c>3</c>.</exception>
    public float GetChannel(int index)
    {
        if (_tag == 0)
            throw new InvalidOperationException("The Authored Color has no value.");

        return index switch
        {
            0 => _first,
            1 => _second,
            2 => _third,
            3 => _alpha,
            _ => throw new ArgumentOutOfRangeException(nameof(index), index, "The channel is not from 0 to 3."),
        };
    }

    /// <summary>Makes a value that differs in one channel, and stays written in the same case, so no other channel passes through <see cref="Color"/>.</summary>
    /// <param name="index">The channel, numbered as in <see cref="GetChannel"/>.</param>
    /// <param name="value">The new value of the channel, in the units of the case. Nothing is clamped.</param>
    /// <returns>The new value.</returns>
    /// <exception cref="InvalidOperationException"><see cref="HasValue"/> is <see langword="false"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is not from <c>0</c> to <c>3</c>.</exception>
    public AuthoredColor WithChannel(int index, float value)
    {
        if (_tag == 0)
            throw new InvalidOperationException("The Authored Color has no value.");

        return index switch
        {
            0 => new(_tag, value, _second, _third, _alpha),
            1 => new(_tag, _first, value, _third, _alpha),
            2 => new(_tag, _first, _second, value, _alpha),
            3 => new(_tag, _first, _second, _third, value),
            _ => throw new ArgumentOutOfRangeException(nameof(index), index, "The channel is not from 0 to 3."),
        };
    }

    /// <summary>Gets whether another value is the same color, even when it is written in another space.</summary>
    /// <param name="other">The other value.</param>
    /// <returns><see langword="true"/> when no channel of the two as <see cref="Color"/> differs by more than <see cref="SameColorTolerance"/>.</returns>
    /// <exception cref="InvalidOperationException">This or <paramref name="other"/> has no value.</exception>
    public bool IsSameColorAs(AuthoredColor other)
    {
        var left = ToColor();
        var right = other.ToColor();

        return MathF.Abs(left.R - right.R) <= SameColorTolerance
            && MathF.Abs(left.G - right.G) <= SameColorTolerance
            && MathF.Abs(left.B - right.B) <= SameColorTolerance
            && MathF.Abs(left.A - right.A) <= SameColorTolerance;
    }

    /// <inheritdoc/>
    public bool Equals(AuthoredColor other) => _tag == other._tag && _first.Equals(other._first) && _second.Equals(other._second) && _third.Equals(other._third) && _alpha.Equals(other._alpha);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is AuthoredColor other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(_tag, _first, _second, _third, _alpha);

    /// <inheritdoc/>
    public override string ToString() => HasValue ? CssColor.Format(this) : "none";

    /// <summary>Gets the tag of a Color Space.</summary>
    /// <param name="space">The space.</param>
    /// <returns>The tag, which is never <c>0</c>.</returns>
    private static byte Tag(ColorSpace space) => (byte)((int)space + 1);
}
