namespace Gooey.Rendering;

/// <summary>The default <see cref="IDamageStrategy"/>: merges regions that lie close, and redraws everything once most of the window is damaged.</summary>
/// <example>
/// <code language="csharp">
/// // Redraw the whole window on every change, which helps to tell a damage tracking problem from a drawing problem.
/// window.DamageStrategy = new MergingDamageStrategy { FullRedrawFraction = 0 };
/// </code>
/// </example>
public sealed record MergingDamageStrategy : IDamageStrategy
{
    /// <summary>Gets the strategy windows and surfaces use unless given another.</summary>
    public static MergingDamageStrategy Default { get; } = new();

    /// <summary>Gets the largest number of regions kept apart. The default is <c>8</c>.</summary>
    public int MaxRegions { get; init; } = 8;

    /// <summary>Gets the largest number of unchanged pixels a merge may add to the redraw. The default is <c>4096</c>.</summary>
    public long MaxWastedPixels { get; init; } = 4096;

    /// <summary>Gets the share of the window, from <c>0</c> to <c>1</c>, above which everything is redrawn. The default is <c>0.5</c>.</summary>
    public double FullRedrawFraction { get; init; } = 0.5;

    /// <inheritdoc/>
    public bool ShouldMerge(PixelRect first, PixelRect second) => first.Union(second).Area - first.Area - second.Area <= MaxWastedPixels;

    /// <inheritdoc/>
    public bool ShouldRedrawEverything(long damagedPixels, PixelSize size) => damagedPixels > FullRedrawFraction * size.Width * size.Height;
}
