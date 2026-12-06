namespace Gooey;

/// <summary>What an Element does with children that do not fit in its rectangle, as the CSS property <c>overflow</c> does it.</summary>
/// <remarks>
/// <para>
/// An Element that clips or scrolls draws the Elements below it only within its rectangle, with the rounded corners of
/// its own radius. It does not clip itself. A <see cref="Positioning.Fixed"/> Element is placed within the window, so
/// the clip of the Elements it is below does not reach it.
/// </para>
/// </remarks>
public enum Overflow
{
    /// <summary>Children are drawn whole, wherever they lie.</summary>
    Visible,

    /// <summary>Children are drawn only within the rectangle of the Element.</summary>
    Clip,

    /// <summary>Children are drawn only within the rectangle of the Element, and the app moves them by setting <see cref="Element.ScrollOffset"/>.</summary>
    Scroll,
}
