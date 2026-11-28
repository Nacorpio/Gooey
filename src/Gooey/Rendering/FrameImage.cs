namespace Gooey.Rendering;

/// <summary>The pixels of one rendered frame, read back from the GPU, in rows from the top.</summary>
/// <remarks>
/// <para>
/// Each pixel is four bytes in the order red, green, blue, alpha, as in <see cref="Rgba32"/>. The image is a copy and
/// never changes after it is created.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var image = headless.Capture();
/// Debug.Assert(image.GetPixel(0, 0) == new Rgba32(51, 102, 204, 255));
/// </code>
/// </example>
public sealed class FrameImage
{
    /// <summary>The pixels, four bytes each, row by row from the top-left corner.</summary>
    private readonly byte[] _pixels;

    /// <summary>Creates an image of a given size from its pixels, which it takes ownership of.</summary>
    /// <param name="size">The size of the image, in pixels.</param>
    /// <param name="pixels">The pixels as red, green, blue and alpha bytes, row by row from the top-left corner.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="size"/> has a negative width or height.</exception>
    /// <exception cref="ArgumentException"><paramref name="pixels"/> does not hold exactly four bytes per pixel of <paramref name="size"/>.</exception>
    public FrameImage(PixelSize size, byte[] pixels)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        ArgumentOutOfRangeException.ThrowIfNegative(size.Width);
        ArgumentOutOfRangeException.ThrowIfNegative(size.Height);

        if (pixels.Length != (long)size.Width * size.Height * 4)
            throw new ArgumentException("The image needs exactly four bytes per pixel.", nameof(pixels));

        Size = size;
        _pixels = pixels;
    }

    /// <summary>Gets the size of the image, in pixels.</summary>
    public PixelSize Size { get; }

    /// <summary>Gets the pixels as red, green, blue and alpha bytes, row by row from the top-left corner.</summary>
    public ReadOnlySpan<byte> Pixels => _pixels;

    /// <summary>Gets one pixel.</summary>
    /// <param name="x">The column, from <c>0</c> at the left.</param>
    /// <param name="y">The row, from <c>0</c> at the top.</param>
    /// <returns>The pixel.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="x"/> or <paramref name="y"/> is outside the image.</exception>
    public Rgba32 GetPixel(int x, int y)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(x);
        ArgumentOutOfRangeException.ThrowIfNegative(y);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(x, Size.Width);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(y, Size.Height);

        var offset = ((y * Size.Width) + x) * 4;

        return new Rgba32(_pixels[offset], _pixels[offset + 1], _pixels[offset + 2], _pixels[offset + 3]);
    }
}
