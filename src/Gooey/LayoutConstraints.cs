namespace Gooey;

/// <summary>The smallest and largest size an Element may have when it is measured, in physical pixels.</summary>
/// <param name="MinWidth">The smallest width, zero or more.</param>
/// <param name="MaxWidth">The largest width, at least <paramref name="MinWidth"/>, or <see cref="float.PositiveInfinity"/> for no limit.</param>
/// <param name="MinHeight">The smallest height, zero or more.</param>
/// <param name="MaxHeight">The largest height, at least <paramref name="MinHeight"/>, or <see cref="float.PositiveInfinity"/> for no limit.</param>
/// <remarks>
/// <para>The default value allows only a size of zero.</para>
/// </remarks>
public readonly record struct LayoutConstraints(float MinWidth, float MaxWidth, float MinHeight, float MaxHeight)
{
    /// <summary>Gets constraints that allow any size.</summary>
    public static LayoutConstraints Unbounded => new(0f, float.PositiveInfinity, 0f, float.PositiveInfinity);

    /// <summary>Gets constraints that allow one size only.</summary>
    /// <param name="size">The size.</param>
    /// <returns>The constraints.</returns>
    public static LayoutConstraints Tight(LayoutSize size) => new(size.Width, size.Width, size.Height, size.Height);

    /// <summary>Gets constraints that allow any size up to a largest one.</summary>
    /// <param name="largest">The largest size.</param>
    /// <returns>The constraints.</returns>
    public static LayoutConstraints Loose(LayoutSize largest) => new(0f, largest.Width, 0f, largest.Height);

    /// <summary>Gets these constraints with smallest sizes of zero.</summary>
    /// <returns>The constraints.</returns>
    public LayoutConstraints Loosen() => new(0f, MaxWidth, 0f, MaxHeight);

    /// <summary>Brings a size within the constraints.</summary>
    /// <param name="size">The size.</param>
    /// <returns>The closest size the constraints allow.</returns>
    public LayoutSize Constrain(LayoutSize size) =>
        new(Math.Min(Math.Max(size.Width, MinWidth), MaxWidth), Math.Min(Math.Max(size.Height, MinHeight), MaxHeight));
}
