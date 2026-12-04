using System.Globalization;
using Gooey.Rendering;

namespace Gooey.Testing;

/// <summary>Compares rendered frames with stored reference images, golden images, and explains any difference.</summary>
/// <remarks>
/// <para>
/// Golden images are 8-bit RGBA PNG files. Store them with the tests and copy them to the test output, then compare a
/// frame from <see cref="HeadlessWindow.Capture"/> with <see cref="AssertMatches"/>.
/// </para>
/// <para>
/// On a mismatch, the helper writes the actual frame as <c>&lt;name&gt;.actual.png</c> and a diff as
/// <c>&lt;name&gt;.diff.png</c> to the failure directory. The diff shows every pixel that differs in red over a faded
/// copy of the reference. To accept a new look, review the actual image and copy it over the reference.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(64, 48));
/// headless.RenderFrames();
/// GoldenImage.AssertMatches(headless.Capture(), Path.Combine(AppContext.BaseDirectory, "Golden", "cleared-window.png"));
/// </code>
/// </example>
public static class GoldenImage
{
    /// <summary>The directory, under the test output, that failed comparisons are written to unless told otherwise.</summary>
    public const string DefaultFailureDirectoryName = "golden-failures";

    /// <summary>The color of a differing pixel in a diff.</summary>
    private static readonly Rgba32 _differenceColor = new(255, 0, 0, 255);

    /// <summary>Saves an image as a PNG file, creating its directory if needed.</summary>
    /// <param name="image">The image.</param>
    /// <param name="path">The path of the file.</param>
    public static void Save(FrameImage image, string path)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentException.ThrowIfNullOrEmpty(path);

        var directory = Path.GetDirectoryName(Path.GetFullPath(path));
        if (directory is not null)
            Directory.CreateDirectory(directory);

        using var stream = File.Create(path);
        Png.Write(image, stream);
    }

    /// <summary>Loads an image from a PNG file.</summary>
    /// <param name="path">The path of the file.</param>
    /// <returns>The image.</returns>
    /// <exception cref="InvalidDataException">The file is not a non-interlaced 8-bit RGBA PNG.</exception>
    public static FrameImage Load(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);

        using var stream = File.OpenRead(path);

        return Png.Read(stream);
    }

    /// <summary>Checks that an image matches its reference image, pixel by pixel.</summary>
    /// <param name="actual">The rendered image.</param>
    /// <param name="referencePath">The path of the reference PNG.</param>
    /// <param name="tolerance">The largest difference allowed in any channel of a pixel, from <c>0</c> to <c>255</c>.</param>
    /// <param name="failureDirectory">
    /// The directory the actual image and the diff are written to on a mismatch. The default is
    /// <see cref="DefaultFailureDirectoryName"/> under <see cref="AppContext.BaseDirectory"/>.
    /// </param>
    /// <exception cref="GoldenImageMismatchException">
    /// The reference does not exist, has another size, or has a pixel that differs by more than <paramref name="tolerance"/>.
    /// </exception>
    public static void AssertMatches(FrameImage actual, string referencePath, int tolerance = 0, string? failureDirectory = null)
    {
        ArgumentNullException.ThrowIfNull(actual);
        ArgumentException.ThrowIfNullOrEmpty(referencePath);
        ArgumentOutOfRangeException.ThrowIfNegative(tolerance);

        failureDirectory ??= Path.Combine(AppContext.BaseDirectory, DefaultFailureDirectoryName);
        var name = Path.GetFileNameWithoutExtension(referencePath);
        var actualPath = Path.Combine(failureDirectory, name + ".actual.png");

        if (!File.Exists(referencePath))
        {
            Save(actual, actualPath);

            throw new GoldenImageMismatchException(
                $"There is no reference image at {referencePath}. The actual image is at {actualPath}; review it and copy it there to make it the reference.");
        }

        var expected = Load(referencePath);
        if (expected.Size != actual.Size)
        {
            Save(actual, actualPath);

            throw new GoldenImageMismatchException(
                $"The reference image {referencePath} is {Describe(expected.Size)} pixels but the actual image is {Describe(actual.Size)}. The actual image is at {actualPath}.");
        }

        var comparison = Compare(expected, actual, tolerance);
        if (comparison.DifferingPixels == 0)
            return;

        var diffPath = Path.Combine(failureDirectory, name + ".diff.png");
        Save(actual, actualPath);
        Save(comparison.Diff, diffPath);

        var total = actual.Size.Width * actual.Size.Height;
        var (x, y) = comparison.LargestAt;
        throw new GoldenImageMismatchException(string.Create(CultureInfo.InvariantCulture,
            $"{comparison.DifferingPixels} of {total} pixels differ from {referencePath} by more than {tolerance}. "
            + $"The largest difference is {comparison.LargestDifference} at ({x}, {y}): expected {expected.GetPixel(x, y)}, actual {actual.GetPixel(x, y)}. "
            + $"The actual image is at {actualPath} and the diff, with differing pixels in red, at {diffPath}."));
    }

    /// <summary>Compares two images of the same size.</summary>
    /// <param name="expected">The reference image.</param>
    /// <param name="actual">The rendered image.</param>
    /// <param name="tolerance">The largest difference allowed in any channel.</param>
    /// <returns>The number of differing pixels, the largest difference and where it is, and the diff image.</returns>
    private static Comparison Compare(FrameImage expected, FrameImage actual, int tolerance)
    {
        var width = actual.Size.Width;
        var height = actual.Size.Height;
        var diff = new byte[width * height * 4];
        var differing = 0;
        var largest = 0;
        var largestAt = (0, 0);

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var a = expected.GetPixel(x, y);
                var b = actual.GetPixel(x, y);
                var difference = Math.Max(Math.Max(Math.Abs(a.R - b.R), Math.Abs(a.G - b.G)), Math.Max(Math.Abs(a.B - b.B), Math.Abs(a.A - b.A)));
                var offset = ((y * width) + x) * 4;

                if (difference > tolerance)
                {
                    differing++;
                    Write(diff, offset, _differenceColor);
                }
                else
                {
                    var gray = (byte)(((a.R + a.G + a.B) / 3 / 4) + 191);
                    Write(diff, offset, new Rgba32(gray, gray, gray, 255));
                }

                if (difference > largest)
                {
                    largest = difference;
                    largestAt = (x, y);
                }
            }
        }

        return new Comparison(differing, largest, largestAt, new FrameImage(actual.Size, diff));
    }

    /// <summary>Writes one pixel into a pixel buffer.</summary>
    /// <param name="pixels">The buffer.</param>
    /// <param name="offset">The index of the pixel's red byte.</param>
    /// <param name="color">The pixel.</param>
    private static void Write(byte[] pixels, int offset, Rgba32 color)
    {
        pixels[offset] = color.R;
        pixels[offset + 1] = color.G;
        pixels[offset + 2] = color.B;
        pixels[offset + 3] = color.A;
    }

    /// <summary>Describes a size as width by height.</summary>
    /// <param name="size">The size.</param>
    /// <returns>The size, such as <c>64 x 48</c>.</returns>
    private static string Describe(PixelSize size) => string.Create(CultureInfo.InvariantCulture, $"{size.Width} x {size.Height}");

    /// <summary>The result of comparing two images.</summary>
    /// <param name="DifferingPixels">The number of pixels that differ by more than the tolerance.</param>
    /// <param name="LargestDifference">The largest difference in any channel of any pixel.</param>
    /// <param name="LargestAt">The column and row of the pixel with the largest difference.</param>
    /// <param name="Diff">The diff image.</param>
    private readonly record struct Comparison(int DifferingPixels, int LargestDifference, (int X, int Y) LargestAt, FrameImage Diff);
}
