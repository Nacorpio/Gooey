namespace Gooey.Rendering.D3D12;

/// <summary>The smaller levels of a picture, each half the size of the one before, which the GPU reads when it draws a picture scaled down.</summary>
/// <remarks>
/// <para>
/// A pixel of a level is the average of the area of the level before that it covers, also when that level has an odd
/// width or height, so no pixel of a picture is skipped. The pixels have premultiplied alpha, which makes the average
/// correct for transparent pixels.
/// </para>
/// </remarks>
internal static class MipLevels
{
    /// <summary>Gets the number of levels of a picture, down to a single pixel, counting the picture itself.</summary>
    /// <param name="size">The size of the picture.</param>
    /// <returns>The number of levels.</returns>
    public static int Count(PixelSize size) => int.Log2(Math.Max(size.Width, size.Height)) + 1;

    /// <summary>Gets the size of a level.</summary>
    /// <param name="size">The size of the picture.</param>
    /// <param name="level">The level, where <c>0</c> is the picture itself.</param>
    /// <returns>The size of the level, at least one pixel in each direction.</returns>
    public static PixelSize Size(PixelSize size, int level) => new(Math.Max(1, size.Width >> level), Math.Max(1, size.Height >> level));

    /// <summary>Gets the number of pixels of some levels of a picture.</summary>
    /// <param name="size">The size of the picture.</param>
    /// <param name="first">The first level counted.</param>
    /// <returns>The number of pixels from <paramref name="first"/> to the last level.</returns>
    public static long Pixels(PixelSize size, int first)
    {
        var pixels = 0L;
        for (var level = first; level < Count(size); level++)
        {
            var levelSize = Size(size, level);
            pixels += (long)levelSize.Width * levelSize.Height;
        }

        return pixels;
    }

    /// <summary>Fills a level from the one before.</summary>
    /// <param name="source">The pixels of the level before, in rows from the top.</param>
    /// <param name="sourceSize">The size of the level before.</param>
    /// <param name="destination">The pixels of the level, which is half as large, rounded down, and at least one pixel.</param>
    public static void Halve(ReadOnlySpan<Rgba32> source, PixelSize sourceSize, Span<Rgba32> destination)
    {
        var width = Math.Max(1, sourceSize.Width / 2);
        var height = Math.Max(1, sourceSize.Height / 2);
        if (sourceSize.Width == width * 2 && sourceSize.Height == height * 2)
        {
            for (var y = 0; y < height; y++)
            {
                var top = source.Slice(y * 2 * sourceSize.Width, sourceSize.Width);
                var bottom = source.Slice(((y * 2) + 1) * sourceSize.Width, sourceSize.Width);
                var row = destination.Slice(y * width, width);
                for (var x = 0; x < width; x++)
                {
                    var a = top[x * 2];
                    var b = top[(x * 2) + 1];
                    var c = bottom[x * 2];
                    var d = bottom[(x * 2) + 1];
                    row[x] = new Rgba32(
                        (byte)((a.R + b.R + c.R + d.R + 2) >> 2),
                        (byte)((a.G + b.G + c.G + d.G + 2) >> 2),
                        (byte)((a.B + b.B + c.B + d.B + 2) >> 2),
                        (byte)((a.A + b.A + c.A + d.A + 2) >> 2));
                }
            }

            return;
        }

        Span<(int Index, int Weight)> columns = stackalloc (int, int)[3];
        Span<(int Index, int Weight)> rows = stackalloc (int, int)[3];
        for (var y = 0; y < height; y++)
        {
            var rowCount = Taps(sourceSize.Height, y, rows);
            for (var x = 0; x < width; x++)
            {
                var columnCount = Taps(sourceSize.Width, x, columns);
                long r = 0, g = 0, b = 0, a = 0, total = 0;
                foreach (var (sourceY, rowWeight) in rows[..rowCount])
                {
                    foreach (var (sourceX, columnWeight) in columns[..columnCount])
                    {
                        var pixel = source[(sourceY * sourceSize.Width) + sourceX];
                        var weight = (long)rowWeight * columnWeight;
                        r += pixel.R * weight;
                        g += pixel.G * weight;
                        b += pixel.B * weight;
                        a += pixel.A * weight;
                        total += weight;
                    }
                }

                var half = total / 2;
                destination[(y * width) + x] = new Rgba32((byte)((r + half) / total), (byte)((g + half) / total), (byte)((b + half) / total), (byte)((a + half) / total));
            }
        }
    }

    /// <summary>Gets the pixels of one direction that a pixel of the next level covers, each weighted by how much of it is covered.</summary>
    /// <param name="length">The width or height of the level before.</param>
    /// <param name="index">The column or row of the next level.</param>
    /// <param name="taps">Takes the columns or rows covered and their weights.</param>
    /// <returns>The number of taps.</returns>
    private static int Taps(int length, int index, Span<(int Index, int Weight)> taps)
    {
        if (length == 1)
        {
            taps[0] = (0, 1);

            return 1;
        }

        var half = length / 2;
        if (length % 2 == 0)
        {
            taps[0] = (index * 2, 1);
            taps[1] = ((index * 2) + 1, 1);

            return 2;
        }

        taps[0] = (index * 2, half - index);
        taps[1] = ((index * 2) + 1, half);
        taps[2] = ((index * 2) + 2, index + 1);

        return 3;
    }
}
