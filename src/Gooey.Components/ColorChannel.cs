namespace Gooey.Components;

/// <summary>One channel of a color as an <see cref="AuthoredColor"/> holds it, with the range a slider for it covers.</summary>
/// <param name="Name">The name of the channel, such as <c>Hue</c>, for its slider.</param>
/// <param name="Minimum">The value at one end of the slider, in the units of the Color Space.</param>
/// <param name="Maximum">The value at the other end of the slider, in the units of the Color Space.</param>
public readonly record struct ColorChannel(string Name, float Minimum, float Maximum)
{
    /// <summary>The index of the opacity, which every Color Space has as its fourth channel.</summary>
    public const int AlphaIndex = 3;

    /// <summary>Gets the length of the range.</summary>
    public float Range => Maximum - Minimum;

    /// <summary>Describes a channel of a Color Space.</summary>
    /// <param name="space">The Color Space.</param>
    /// <param name="index">The channel, numbered as in <see cref="AuthoredColor.GetChannel"/>: from <c>0</c> to <c>2</c> for the color and <see cref="AlphaIndex"/> for the opacity.</param>
    /// <returns>The channel.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="space"/> is not a Color Space, or <paramref name="index"/> is not from <c>0</c> to <c>3</c>.</exception>
    public static ColorChannel Of(ColorSpace space, int index)
    {
        if (index == AlphaIndex)
            return new("Alpha", 0f, 1f);

        return (space, index) switch
        {
            (ColorSpace.Srgb or ColorSpace.DisplayP3, 0) => new("Red", 0f, 1f),
            (ColorSpace.Srgb or ColorSpace.DisplayP3, 1) => new("Green", 0f, 1f),
            (ColorSpace.Srgb or ColorSpace.DisplayP3, 2) => new("Blue", 0f, 1f),
            (ColorSpace.Hsl, 0) or (ColorSpace.Hsv, 0) => new("Hue", 0f, 360f),
            (ColorSpace.Hsl, 1) or (ColorSpace.Hsv, 1) => new("Saturation", 0f, 1f),
            (ColorSpace.Hsl, 2) => new("Lightness", 0f, 1f),
            (ColorSpace.Hsv, 2) => new("Value", 0f, 1f),
            (ColorSpace.OkLab, 0) or (ColorSpace.OkLch, 0) => new("Lightness", 0f, 1f),
            (ColorSpace.OkLab, 1) => new("A", -0.4f, 0.4f),
            (ColorSpace.OkLab, 2) => new("B", -0.4f, 0.4f),
            (ColorSpace.OkLch, 1) => new("Chroma", 0f, 0.4f),
            (ColorSpace.OkLch, 2) => new("Hue", 0f, 360f),
            _ => throw new ArgumentOutOfRangeException(nameof(index), index, "The Color Space has no such channel."),
        };
    }
}
