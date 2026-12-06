namespace Gooey;

/// <summary>How an Element is positioned, as the CSS property <c>position</c> does it.</summary>
/// <remarks>
/// <para>
/// A positioned Element, which is any but <see cref="Static"/>, is drawn above the Elements that are not, and is the
/// reference for the Absolute Elements below it. Its offsets are logical (<see cref="PositionOffsets"/>), so one value
/// serves left-to-right and right-to-left subtrees.
/// </para>
/// </remarks>
public enum Positioning
{
    /// <summary>The Element is placed as its parent's layout places it, or where it was given.</summary>
    Static,

    /// <summary>The Element is placed as a static one is, then moved by its offsets, which takes no room from its siblings and gives them none.</summary>
    Relative,

    /// <summary>The Element takes no room in the layout of its parent, and is placed by its offsets within its nearest positioned ancestor, or within the window where it has none.</summary>
    Absolute,

    /// <summary>The Element takes no room in the layout of its parent, and is placed by its offsets within the window.</summary>
    Fixed,

    /// <summary>The Element is placed as a static one is, then kept inside the scrolling ancestor by its offsets while its parent is in view, so a heading stays at the edge of its section.</summary>
    Sticky,
}
