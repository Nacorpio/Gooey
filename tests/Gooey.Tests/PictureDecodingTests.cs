using System.Buffers.Binary;
using Gooey;
using Gooey.Platform;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that an Image shows an encoded file, decoded through the replaceable decoder of the platform.</summary>
public sealed class PictureDecodingTests
{
    /// <summary>The size of the windows of these tests.</summary>
    private static readonly PixelSize _size = new(64, 48);

    /// <summary>Checks that the bytes of a PNG file decode to its pixels, with its transparency, and that an Image shows them.</summary>
    [Test]
    public async Task An_image_shows_the_pixels_of_an_encoded_png()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, _size);
        var png = EncodePng(new PixelSize(2, 2), [255, 0, 0, 255, 0, 255, 0, 255, 0, 0, 255, 255, 255, 255, 255, 0]);

        var picture = headless.Platform.PictureDecoder.Decode(png);
        headless.Window.AddImage(new Rect(0f, 0f, 2f, 2f), picture);
        headless.RenderFrames();

        await Assert.That(picture.Size).IsEqualTo(new PixelSize(2, 2));
        await Assert.That(string.Join(' ', gpu.LastFrame.Images.Span[0].Pixels.ToArray())).IsEqualTo("#FF0000FF #00FF00FF #0000FFFF #00000000");
    }

    /// <summary>Checks that a file is decoded from its path.</summary>
    [Test]
    public async Task A_picture_is_decoded_from_a_file()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var path = Path.Combine(Path.GetTempPath(), $"gooey-{Guid.NewGuid():N}.bmp");
        File.WriteAllBytes(path, EncodeBmp(3, 2));
        try
        {
            var picture = headless.Window.Environment.Get<IPictureDecoder>().DecodeFile(path);

            await Assert.That(picture.Size).IsEqualTo(new PixelSize(3, 2));
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Checks that bytes that are no picture, and a damaged file, are refused as invalid data.</summary>
    [Test]
    public async Task Bytes_that_are_no_picture_are_refused()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var decoder = headless.Platform.PictureDecoder;
        var truncated = EncodePng(new PixelSize(2, 2), new byte[16])[..40];

        await Assert.That(() => decoder.Decode([])).Throws<InvalidDataException>();
        await Assert.That(() => decoder.Decode("not a picture at all"u8)).Throws<InvalidDataException>();
        await Assert.That(() => decoder.Decode(truncated)).Throws<InvalidDataException>();
    }

    /// <summary>Checks that decoding works on any thread, whatever its COM apartment, so apps can decode in the background.</summary>
    [Test]
    public async Task Pictures_decode_on_any_thread()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size);
        var decoder = headless.Platform.PictureDecoder;
        var bmp = EncodeBmp(4, 4);
        var results = new List<string>();

        foreach (var apartment in new[] { ApartmentState.STA, ApartmentState.MTA })
        {
            var thread = new Thread(() =>
            {
                try
                {
                    results.Add(decoder.Decode(bmp).Size.ToString());
                }
                catch (Exception exception)
                {
                    results.Add(exception.Message);
                }
            });
            if (OperatingSystem.IsWindows())
                thread.SetApartmentState(apartment);
            thread.Start();
            thread.Join();
        }

        await Assert.That(string.Join('|', results)).IsEqualTo($"{new PixelSize(4, 4)}|{new PixelSize(4, 4)}");
    }

    /// <summary>Checks that a Component decodes with the decoder the platform of the app provides, in place of that of Windows.</summary>
    [Test]
    public async Task An_app_replaces_the_decoder_through_its_platform()
    {
        var gpu = new RecordingGpuBackend();
        var platform = new HeadlessPlatform { PictureDecoder = new NamedColorDecoder() };
        using var window = new Window(platform, gpu, new WindowOptions("Test", _size));

        window.Mount(Swatch, "#336699");
        platform.RunPendingFrames();
        window.Flush();

        await Assert.That(string.Join(' ', gpu.LastFrame.Images.Span[0].Pixels.ToArray())).IsEqualTo("#336699FF");
    }

    /// <summary>Checks that a value of the app in the Environment replaces the decoder of the platform.</summary>
    [Test]
    public async Task An_app_replaces_the_decoder_through_the_environment()
    {
        var replacement = new NamedColorDecoder();
        var environment = EnvironmentValues.Empty.With<IPictureDecoder>(replacement);

        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size, environment);

        await Assert.That(headless.Window.Environment.Get<IPictureDecoder>()).IsSameReferenceAs(replacement);
    }

    /// <summary>The Component of a swatch: an Image of whatever the decoder makes of a text.</summary>
    /// <param name="setup">The setup.</param>
    /// <param name="encoded">The text that stands for an encoded file.</param>
    /// <returns>The Image.</returns>
    private static Element Swatch(ComponentSetup setup, string encoded)
    {
        var picture = setup.Environment.Get<IPictureDecoder>().Decode(System.Text.Encoding.ASCII.GetBytes(encoded));

        return setup.AddImage(new Rect(0f, 0f, 8f, 8f), picture);
    }

    /// <summary>Helper: encodes pixels as a PNG file.</summary>
    /// <param name="size">The size.</param>
    /// <param name="pixels">The pixels as red, green, blue and alpha bytes.</param>
    /// <returns>The bytes of the file.</returns>
    private static byte[] EncodePng(PixelSize size, byte[] pixels)
    {
        var path = Path.Combine(Path.GetTempPath(), $"gooey-{Guid.NewGuid():N}.png");
        GoldenImage.Save(new FrameImage(size, pixels), path);
        try
        {
            return File.ReadAllBytes(path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Helper: encodes a black picture as a 24-bit BMP file, a format Gooey itself cannot write.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>The bytes of the file.</returns>
    private static byte[] EncodeBmp(int width, int height)
    {
        var rowBytes = ((width * 3) + 3) / 4 * 4;
        var bytes = new byte[54 + (rowBytes * height)];
        "BM"u8.CopyTo(bytes);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(2), bytes.Length);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(10), 54);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(14), 40);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(18), width);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(22), height);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(26), 1);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(28), 24);

        return bytes;
    }

    /// <summary>A decoder that reads a hexadecimal color instead of a file, as an app with a format of its own would.</summary>
    private sealed class NamedColorDecoder : IPictureDecoder
    {
        /// <inheritdoc/>
        public Picture Decode(ReadOnlySpan<byte> encoded)
        {
            var value = Convert.FromHexString(System.Text.Encoding.ASCII.GetString(encoded[1..]));

            return new Picture(new PixelSize(1, 1), [new Rgba32(value[0], value[1], value[2], 255)]);
        }
    }
}
