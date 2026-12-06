namespace Gooey.Rendering;

/// <summary>A small set of regions of a window that must be redrawn, none of which overlap.</summary>
/// <remarks>
/// <para>
/// Adding a region clips it to the window, merges it with the regions it overlaps or that its
/// <see cref="IDamageStrategy"/> says to merge it with, and keeps at most <see cref="IDamageStrategy.MaxRegions"/>.
/// Once the strategy says that redrawing everything is cheaper, the set holds one region, the whole window.
/// </para>
/// <para>
/// The set is created with all of its memory, so changing it allocates nothing. It is not thread-safe.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var damage = new DamageRegions();
/// damage.Resize(new PixelSize(800, 600));
/// damage.Clear();
/// damage.Add(new PixelRect(10, 10, 40, 20));
/// foreach (var region in damage.Regions)
///     Redraw(region);
/// </code>
/// </example>
public sealed class DamageRegions
{
    /// <summary>The regions; the first <see cref="_count"/> are in use.</summary>
    private readonly PixelRect[] _regions;

    /// <summary>The number of regions.</summary>
    private int _count;

    /// <summary>Creates an empty set for a window with no area; give it one with <see cref="Resize"/>.</summary>
    /// <param name="strategy">How regions are merged, or <see langword="null"/> for <see cref="MergingDamageStrategy.Default"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">The <see cref="IDamageStrategy.MaxRegions"/> of <paramref name="strategy"/> is less than <c>1</c>.</exception>
    public DamageRegions(IDamageStrategy? strategy = null)
    {
        Strategy = strategy ?? MergingDamageStrategy.Default;
        ArgumentOutOfRangeException.ThrowIfLessThan(Strategy.MaxRegions, 1, nameof(strategy));

        _regions = new PixelRect[Strategy.MaxRegions];
    }

    /// <summary>Gets how regions are merged.</summary>
    public IDamageStrategy Strategy { get; }

    /// <summary>Gets the size of the window the regions are clipped to.</summary>
    public PixelSize Size { get; private set; }

    /// <summary>Gets whether the whole window must be redrawn.</summary>
    public bool CoversEverything { get; private set; }

    /// <summary>Gets or sets the pixels that regions are limited to while they are added, or <see langword="null"/> for the whole window.</summary>
    /// <remarks>An Element that clips its children sets it while it adds what they paint, so pixels they cannot reach are not redrawn.</remarks>
    internal PixelRect? Limit { get; set; }

    /// <summary>Gets the regions to redraw. They are valid until the set next changes.</summary>
    public ReadOnlySpan<PixelRect> Regions => _regions.AsSpan(0, _count);

    /// <summary>Gives the set a window of a new size, all of which must be redrawn.</summary>
    /// <param name="size">The size, in physical pixels.</param>
    public void Resize(PixelSize size)
    {
        Size = size;
        AddEverything();
    }

    /// <summary>Forgets every region, once they are redrawn.</summary>
    public void Clear()
    {
        _count = 0;
        CoversEverything = false;
    }

    /// <summary>Marks the whole window to be redrawn.</summary>
    public void AddEverything()
    {
        CoversEverything = true;
        _count = Size.IsEmpty ? 0 : 1;
        _regions[0] = new PixelRect(0, 0, Size.Width, Size.Height);
    }

    /// <summary>Adds a region to redraw.</summary>
    /// <param name="region">The region. What lies outside the window is ignored.</param>
    public void Add(PixelRect region)
    {
        if (CoversEverything)
            return;

        region = region.Intersect(new PixelRect(0, 0, Size.Width, Size.Height));
        if (Limit is { } limit)
            region = region.Intersect(limit);

        if (region.IsEmpty)
            return;

        // A union can reach regions that neither of its parts did, so look again after every merge.
        while (true)
        {
            var other = FindMerge(region);
            if (other < 0)
            {
                if (_count < _regions.Length)
                    break;

                other = FindClosest(region);
            }

            region = region.Union(_regions[other]);
            _regions.AsSpan(other + 1, _count - other - 1).CopyTo(_regions.AsSpan(other));
            _count--;
        }

        _regions[_count++] = region;

        var damaged = 0L;
        foreach (var kept in Regions)
            damaged += kept.Area;

        if (Strategy.ShouldRedrawEverything(damaged, Size))
            AddEverything();
    }

    /// <summary>Adds several regions to redraw.</summary>
    /// <param name="regions">The regions.</param>
    public void Add(ReadOnlySpan<PixelRect> regions)
    {
        foreach (var region in regions)
            Add(region);
    }

    /// <summary>Finds a region that must or should be merged with another.</summary>
    /// <param name="region">The region being added.</param>
    /// <returns>The index of a kept region, or <c>-1</c> when there is none.</returns>
    private int FindMerge(PixelRect region)
    {
        for (var i = 0; i < _count; i++)
        {
            if (_regions[i].Intersects(region) || Strategy.ShouldMerge(_regions[i], region))
                return i;
        }

        return -1;
    }

    /// <summary>Finds the region whose union with another adds the fewest pixels.</summary>
    /// <param name="region">The region being added.</param>
    /// <returns>The index of a kept region.</returns>
    private int FindClosest(PixelRect region)
    {
        var closest = 0;
        var least = long.MaxValue;
        for (var i = 0; i < _count; i++)
        {
            var added = _regions[i].Union(region).Area - _regions[i].Area;
            if (added < least)
            {
                least = added;
                closest = i;
            }
        }

        return closest;
    }
}
