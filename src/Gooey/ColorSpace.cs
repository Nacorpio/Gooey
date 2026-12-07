namespace Gooey;

/// <summary>The Color Spaces an <see cref="AuthoredColor"/> can be written in.</summary>
public enum ColorSpace
{
    /// <summary>Extended sRGB, as held by <see cref="Color"/>.</summary>
    Srgb,

    /// <summary>Display P3, as held by <see cref="DisplayP3"/>.</summary>
    DisplayP3,

    /// <summary>Hue, saturation and lightness, as held by <see cref="Hsl"/>.</summary>
    Hsl,

    /// <summary>Hue, saturation and value, as held by <see cref="Hsv"/>.</summary>
    Hsv,

    /// <summary>OKLab, as held by <see cref="OkLab"/>.</summary>
    OkLab,

    /// <summary>OKLCH, as held by <see cref="OkLch"/>.</summary>
    OkLch,
}
