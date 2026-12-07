namespace Gooey;

/// <summary>The part of an Element that can be seen, along the vertical axis, measured from the top of that Element.</summary>
/// <param name="Start">The distance from the top of the Element to the top of what can be seen, in physical pixels. It is negative when the Element starts below the top of the view.</param>
/// <param name="End">The distance from the top of the Element to the bottom of what can be seen, in physical pixels.</param>
/// <remarks>
/// <para>
/// What can be seen is the view of the nearest scrolling ancestor, or the client area of the window when there is none.
/// A virtualizing layout builds only the children within it (ADR-0028).
/// </para>
/// </remarks>
public readonly record struct LayoutViewport(float Start, float End)
{
    /// <summary>Gets the extent of what can be seen, in physical pixels.</summary>
    public float Extent => End - Start;
}
