namespace Gooey;

/// <summary>What an Element does with content that does not fit in its rectangle, as the CSS property <c>overflow</c> does it.</summary>
/// <remarks>
/// <para>
/// Clipping applies to the whole subtree, including rounded corners: a <see cref="Box"/> clips to its corner radius. A
/// scrolling Element lays its children out at their natural size and moves them when its offset changes, so scrolling
/// measures and arranges nothing.
/// </para>
/// </remarks>
public enum Overflow
{
    /// <summary>The content is drawn where it is, over the edge of the Element if it reaches there.</summary>
    Visible,

    /// <summary>The content is clipped to the rectangle of the Element, including rounded corners.</summary>
    Clip,

    /// <summary>The content is clipped, and the app scrolls it with <see cref="Element.ScrollOffset"/>.</summary>
    Scroll,
}
