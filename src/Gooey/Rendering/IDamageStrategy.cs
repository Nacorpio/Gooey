namespace Gooey.Rendering;

/// <summary>Decides how the damaged regions of a window are merged, and when redrawing everything is cheaper.</summary>
/// <remarks>
/// <para>
/// <see cref="DamageRegions"/> asks the strategy as regions are added. It always merges regions that share a pixel,
/// whatever the strategy says, because backends rely on regions that do not overlap.
/// </para>
/// <para>
/// Set <see cref="Window.DamageStrategy"/> to replace the default, <see cref="MergingDamageStrategy"/>. The window
/// calls its strategy on the UI thread, only for what changed.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// window.DamageStrategy = new MergingDamageStrategy { MaxRegions = 4 };
/// </code>
/// </example>
public interface IDamageStrategy
{
    /// <summary>Gets the largest number of regions kept apart, at least <c>1</c>. Further regions are merged into the closest one.</summary>
    public int MaxRegions { get; }

    /// <summary>Gets whether two regions that share no pixel should be redrawn as their union.</summary>
    /// <param name="first">One region.</param>
    /// <param name="second">The other region.</param>
    /// <returns><see langword="true"/> to merge them.</returns>
    public bool ShouldMerge(PixelRect first, PixelRect second);

    /// <summary>Gets whether so much is damaged that redrawing the whole window is cheaper than redrawing the regions.</summary>
    /// <param name="damagedPixels">The number of pixels in all regions together.</param>
    /// <param name="size">The size of the window.</param>
    /// <returns><see langword="true"/> to redraw everything.</returns>
    public bool ShouldRedrawEverything(long damagedPixels, PixelSize size);
}
