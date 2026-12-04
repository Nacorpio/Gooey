namespace Gooey;

/// <summary>A color in extended sRGB, gamma-encoded as in CSS, with straight alpha (ADR-0027).</summary>
/// <param name="R">The red channel, where <c>0</c> to <c>1</c> is the sRGB range.</param>
/// <param name="G">The green channel, where <c>0</c> to <c>1</c> is the sRGB range.</param>
/// <param name="B">The blue channel, where <c>0</c> to <c>1</c> is the sRGB range.</param>
/// <param name="A">The opacity, from <c>0</c> (transparent) to <c>1</c> (opaque).</param>
public readonly record struct Color(float R, float G, float B, float A = 1f)
{
    /// <summary>Gets opaque black.</summary>
    public static Color Black => new(0f, 0f, 0f);

    /// <summary>Gets opaque white.</summary>
    public static Color White => new(1f, 1f, 1f);
}
