namespace Gooey;

/// <summary>How a flex layout shares out the room that items or lines leave unused along an axis.</summary>
public enum FlexDistribution
{
    /// <summary>Items are packed at the start, and the room is left at the end.</summary>
    Start,

    /// <summary>Items are packed at the end, and the room is left at the start.</summary>
    End,

    /// <summary>Items are packed in the middle, with half of the room on each side.</summary>
    Center,

    /// <summary>The room is shared equally between neighbors, with none before the first or after the last. One item goes to the start.</summary>
    SpaceBetween,

    /// <summary>The room is shared equally around each item, so the edges get half as much as the gaps between neighbors.</summary>
    SpaceAround,

    /// <summary>The room is shared equally between neighbors and before the first and after the last.</summary>
    SpaceEvenly,

    /// <summary>Lines grow equally to take the room. For the distribution of items along the axis it means <see cref="Start"/>.</summary>
    Stretch,
}
