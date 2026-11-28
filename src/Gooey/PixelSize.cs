namespace Gooey;

/// <summary>A size in physical pixels, such as the client area of a window or a swap chain.</summary>
/// <param name="Width">The width, in pixels.</param>
/// <param name="Height">The height, in pixels.</param>
public readonly record struct PixelSize(int Width, int Height)
{
    /// <summary>Gets whether the size has no area, as a minimized window has.</summary>
    public bool IsEmpty => Width <= 0 || Height <= 0;
}
