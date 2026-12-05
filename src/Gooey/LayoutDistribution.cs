namespace Gooey;

/// <summary>How a layout shares out the room its children or lines leave free along an axis, as <c>justify-content</c> and <c>align-content</c> do in CSS.</summary>
/// <remarks>
/// <para>
/// Where there is no room to share, because the content overflows, the three values that put room between items act as
/// <see cref="Start"/>, while <see cref="Center"/> and <see cref="End"/> overflow past the start edge.
/// </para>
/// </remarks>
public enum LayoutDistribution
{
    /// <summary>The free room is left at the end.</summary>
    Start,

    /// <summary>The free room is left at the start.</summary>
    End,

    /// <summary>The free room is split between the start and the end.</summary>
    Center,

    /// <summary>The free room is put between neighbors, none at the start or end. A single item stays at the start.</summary>
    SpaceBetween,

    /// <summary>Each item gets the same room on both sides, so neighbors are twice as far apart as the ends. A single item is centered.</summary>
    SpaceAround,

    /// <summary>The room at the start, between neighbors and at the end is the same.</summary>
    SpaceEvenly,

    /// <summary>The lines of a wrapping layout grow to share the free room. Where items are placed along a line, it acts as <see cref="Start"/>.</summary>
    Stretch,
}
