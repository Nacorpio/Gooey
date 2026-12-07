namespace Gooey;

/// <summary>The WCAG 2.2 contrast of a text color on a background color, and whether it passes each level.</summary>
/// <param name="Ratio">The contrast ratio, from <c>1</c> (no contrast) to <c>21</c> (black on white). It is not rounded, because a ratio of 4.499 fails a threshold of 4.5.</param>
/// <remarks>Large text is at least 18 points, or 14 points in bold (WCAG 2.2, success criteria 1.4.3 and 1.4.6).</remarks>
public readonly record struct WcagContrast(double Ratio)
{
    /// <summary>Gets whether normal text passes level AA, which needs a ratio of at least <c>4.5</c>.</summary>
    public bool PassesAaForNormalText => Ratio >= 4.5;

    /// <summary>Gets whether large text passes level AA, which needs a ratio of at least <c>3</c>.</summary>
    public bool PassesAaForLargeText => Ratio >= 3d;

    /// <summary>Gets whether normal text passes level AAA, which needs a ratio of at least <c>7</c>.</summary>
    public bool PassesAaaForNormalText => Ratio >= 7d;

    /// <summary>Gets whether large text passes level AAA, which needs a ratio of at least <c>4.5</c>.</summary>
    public bool PassesAaaForLargeText => Ratio >= 4.5;
}
