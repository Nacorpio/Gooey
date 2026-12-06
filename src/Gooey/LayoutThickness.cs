namespace Gooey;

/// <summary>A distance on each side of a rectangle, in physical pixels and logical directions, as used for padding and margins.</summary>
/// <param name="Start">The distance at the start edge, which is where lines of the flow start.</param>
/// <param name="Top">The distance at the top edge.</param>
/// <param name="End">The distance at the end edge.</param>
/// <param name="Bottom">The distance at the bottom edge.</param>
public readonly record struct LayoutThickness(float Start, float Top, float End, float Bottom)
{
    /// <summary>Creates a thickness with the same distance on every side.</summary>
    /// <param name="all">The distance.</param>
    public LayoutThickness(float all)
        : this(all, all, all, all)
    {
    }

    /// <summary>Gets the distances at the start and end edges added together.</summary>
    public float Inline => Start + End;

    /// <summary>Gets the distances at the top and bottom edges added together.</summary>
    public float Block => Top + Bottom;
}
