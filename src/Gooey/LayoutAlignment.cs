namespace Gooey;

/// <summary>Where a layout places a child across its axis.</summary>
public enum LayoutAlignment
{
    /// <summary>The child gets the whole extent, unless it has a size of its own across the axis, which it keeps at the start.</summary>
    Stretch,

    /// <summary>The child keeps its size at the start: the start edge of a vertical stack, and the top of a horizontal one.</summary>
    Start,

    /// <summary>The child keeps its size in the middle, moved to a whole pixel.</summary>
    Center,

    /// <summary>The child keeps its size at the end: the end edge of a vertical stack, and the bottom of a horizontal one.</summary>
    End,
}
