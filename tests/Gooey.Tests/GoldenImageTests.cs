using Gooey;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that the golden-image helper compares a frame with a stored reference and explains a mismatch.</summary>
public sealed class GoldenImageTests
{
    /// <summary>Checks that an image saved as a reference reads back with the same size and pixels.</summary>
    [Test]
    public async Task A_saved_image_loads_with_the_same_pixels()
    {
        var directory = CreateDirectory();
        var image = Solid(new PixelSize(3, 2), new Rgba32(10, 20, 30, 255));
        var path = Path.Combine(directory, "solid.png");

        GoldenImage.Save(image, path);
        var loaded = GoldenImage.Load(path);

        await Assert.That(loaded.Size).IsEqualTo(new PixelSize(3, 2));
        await Assert.That(loaded.Pixels.SequenceEqual(image.Pixels)).IsTrue();
    }

    /// <summary>Checks that an image matching its reference passes.</summary>
    [Test]
    public async Task An_image_equal_to_its_reference_matches()
    {
        var directory = CreateDirectory();
        var reference = Path.Combine(directory, "reference.png");
        GoldenImage.Save(Solid(new PixelSize(4, 4), new Rgba32(1, 2, 3, 255)), reference);

        GoldenImage.AssertMatches(Solid(new PixelSize(4, 4), new Rgba32(1, 2, 3, 255)), reference, failureDirectory: directory);

        await Assert.That(File.Exists(Path.Combine(directory, "reference.actual.png"))).IsFalse();
    }

    /// <summary>Checks that a difference within the tolerance still matches.</summary>
    [Test]
    public async Task A_difference_within_the_tolerance_matches()
    {
        var directory = CreateDirectory();
        var reference = Path.Combine(directory, "reference.png");
        GoldenImage.Save(Solid(new PixelSize(2, 2), new Rgba32(100, 100, 100, 255)), reference);

        GoldenImage.AssertMatches(Solid(new PixelSize(2, 2), new Rgba32(102, 99, 100, 255)), reference, tolerance: 2, failureDirectory: directory);

        await Assert.That(File.Exists(Path.Combine(directory, "reference.diff.png"))).IsFalse();
    }

    /// <summary>Checks that a mismatch names the differing pixels and writes the actual image and a diff.</summary>
    [Test]
    public async Task A_mismatch_explains_the_difference_and_writes_the_actual_image_and_a_diff()
    {
        var directory = CreateDirectory();
        var reference = Path.Combine(directory, "reference.png");
        GoldenImage.Save(Solid(new PixelSize(4, 3), new Rgba32(0, 0, 0, 255)), reference);
        var pixels = Solid(new PixelSize(4, 3), new Rgba32(0, 0, 0, 255)).Pixels.ToArray();
        pixels[((1 * 4) + 2) * 4] = 200;
        var actual = new FrameImage(new PixelSize(4, 3), pixels);

        var exception = Assert.Throws<GoldenImageMismatchException>(() => GoldenImage.AssertMatches(actual, reference, failureDirectory: directory));
        var diff = GoldenImage.Load(Path.Combine(directory, "reference.diff.png"));

        await Assert.That(exception!.Message).Contains("1 of 12 pixels differ");
        await Assert.That(exception.Message).Contains("(2, 1)");
        await Assert.That(exception.Message).Contains("#000000FF");
        await Assert.That(exception.Message).Contains("#C80000FF");
        await Assert.That(GoldenImage.Load(Path.Combine(directory, "reference.actual.png")).GetPixel(2, 1)).IsEqualTo(new Rgba32(200, 0, 0, 255));
        await Assert.That(diff.GetPixel(2, 1)).IsEqualTo(new Rgba32(255, 0, 0, 255));
        await Assert.That(diff.GetPixel(0, 0)).IsNotEqualTo(new Rgba32(255, 0, 0, 255));
    }

    /// <summary>Checks that an image of another size fails with both sizes in the message.</summary>
    [Test]
    public async Task An_image_of_another_size_fails_with_both_sizes()
    {
        var directory = CreateDirectory();
        var reference = Path.Combine(directory, "reference.png");
        GoldenImage.Save(Solid(new PixelSize(4, 3), new Rgba32(0, 0, 0, 255)), reference);

        var exception = Assert.Throws<GoldenImageMismatchException>(() =>
            GoldenImage.AssertMatches(Solid(new PixelSize(5, 3), new Rgba32(0, 0, 0, 255)), reference, failureDirectory: directory));

        await Assert.That(exception!.Message).Contains("4 x 3");
        await Assert.That(exception.Message).Contains("5 x 3");
    }

    /// <summary>Checks that a missing reference fails and writes the actual image, ready to be reviewed and stored.</summary>
    [Test]
    public async Task A_missing_reference_fails_and_writes_the_actual_image()
    {
        var directory = CreateDirectory();
        var reference = Path.Combine(directory, "missing.png");

        var exception = Assert.Throws<GoldenImageMismatchException>(() =>
            GoldenImage.AssertMatches(Solid(new PixelSize(2, 2), new Rgba32(0, 0, 0, 255)), reference, failureDirectory: directory));

        await Assert.That(exception!.Message).Contains("no reference image");
        await Assert.That(File.Exists(Path.Combine(directory, "missing.actual.png"))).IsTrue();
    }

    /// <summary>Helper: creates an empty directory for one test.</summary>
    /// <returns>The directory's path.</returns>
    private static string CreateDirectory() =>
        Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "gooey-golden-tests", Guid.NewGuid().ToString("N"))).FullName;

    /// <summary>Helper: creates an image of one color.</summary>
    /// <param name="size">The size of the image.</param>
    /// <param name="color">The color of every pixel.</param>
    /// <returns>The image.</returns>
    private static FrameImage Solid(PixelSize size, Rgba32 color)
    {
        var pixels = new byte[size.Width * size.Height * 4];
        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = color.R;
            pixels[i + 1] = color.G;
            pixels[i + 2] = color.B;
            pixels[i + 3] = color.A;
        }

        return new FrameImage(size, pixels);
    }
}
