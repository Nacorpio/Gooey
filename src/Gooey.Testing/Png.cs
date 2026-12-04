using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using Gooey.Rendering;

namespace Gooey.Testing;

/// <summary>Reads and writes 8-bit RGBA PNG files, enough for golden images without an imaging library.</summary>
internal static class Png
{
    /// <summary>The eight bytes every PNG file starts with.</summary>
    private static readonly byte[] _signature = [137, 80, 78, 71, 13, 10, 26, 10];

    /// <summary>The CRC-32 table of the PNG chunk checksum.</summary>
    private static readonly uint[] _crcTable = CreateCrcTable();

    /// <summary>Writes an image as a non-interlaced 8-bit RGBA PNG.</summary>
    /// <param name="image">The image.</param>
    /// <param name="stream">The stream to write to.</param>
    public static void Write(FrameImage image, Stream stream)
    {
        var width = image.Size.Width;
        var height = image.Size.Height;

        stream.Write(_signature);

        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
        header[8] = 8;
        header[9] = 6;
        WriteChunk(stream, "IHDR", header);

        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            var rowLength = width * 4;
            for (var y = 0; y < height; y++)
            {
                zlib.WriteByte(0);
                zlib.Write(image.Pixels.Slice(y * rowLength, rowLength));
            }
        }

        WriteChunk(stream, "IDAT", compressed.ToArray());
        WriteChunk(stream, "IEND", []);
    }

    /// <summary>Reads a non-interlaced 8-bit RGBA PNG.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <returns>The image.</returns>
    /// <exception cref="InvalidDataException">The stream is not a PNG, or not a non-interlaced 8-bit RGBA one.</exception>
    public static FrameImage Read(Stream stream)
    {
        var signature = new byte[_signature.Length];
        stream.ReadExactly(signature);
        if (!signature.AsSpan().SequenceEqual(_signature))
            throw new InvalidDataException("The file is not a PNG.");

        var width = 0;
        var height = 0;
        using var data = new MemoryStream();
        var lengthAndType = new byte[8];
        while (true)
        {
            stream.ReadExactly(lengthAndType);
            var length = BinaryPrimitives.ReadInt32BigEndian(lengthAndType);
            var type = Encoding.ASCII.GetString(lengthAndType, 4, 4);
            var body = new byte[length];
            stream.ReadExactly(body);
            stream.ReadExactly(new byte[4]);

            if (type == "IHDR")
            {
                width = BinaryPrimitives.ReadInt32BigEndian(body);
                height = BinaryPrimitives.ReadInt32BigEndian(body.AsSpan(4));
                if (body[8] != 8 || body[9] != 6 || body[12] != 0)
                    throw new InvalidDataException("Golden images must be non-interlaced 8-bit RGBA PNGs.");
            }
            else if (type == "IDAT")
            {
                data.Write(body);
            }
            else if (type == "IEND")
            {
                break;
            }
        }

        data.Position = 0;
        using var zlib = new ZLibStream(data, CompressionMode.Decompress);
        var rowLength = width * 4;
        var pixels = new byte[rowLength * height];
        var row = new byte[rowLength];
        var previous = new byte[rowLength];
        for (var y = 0; y < height; y++)
        {
            var filter = zlib.ReadByte();
            zlib.ReadExactly(row);
            Unfilter(filter, row, previous);
            row.CopyTo(pixels, y * rowLength);
            (row, previous) = (previous, row);
        }

        return new FrameImage(new PixelSize(width, height), pixels);
    }

    /// <summary>Reverses the filter of one row, in place.</summary>
    /// <param name="filter">The filter type, from <c>0</c> to <c>4</c>.</param>
    /// <param name="row">The filtered row, unfiltered on return.</param>
    /// <param name="previous">The unfiltered row above, all zero for the first row.</param>
    /// <exception cref="InvalidDataException"><paramref name="filter"/> is not a PNG filter type.</exception>
    private static void Unfilter(int filter, byte[] row, byte[] previous)
    {
        const int BytesPerPixel = 4;
        for (var i = 0; i < row.Length; i++)
        {
            var left = i >= BytesPerPixel ? row[i - BytesPerPixel] : 0;
            var up = previous[i];
            var upLeft = i >= BytesPerPixel ? previous[i - BytesPerPixel] : 0;
            var predicted = filter switch
            {
                0 => 0,
                1 => left,
                2 => up,
                3 => (left + up) / 2,
                4 => Paeth(left, up, upLeft),
                _ => throw new InvalidDataException($"The PNG has an unknown row filter {filter}."),
            };
            row[i] = (byte)(row[i] + predicted);
        }
    }

    /// <summary>Predicts a byte from its neighbors, as the PNG Paeth filter does.</summary>
    /// <param name="left">The byte to the left.</param>
    /// <param name="up">The byte above.</param>
    /// <param name="upLeft">The byte above and to the left.</param>
    /// <returns>The neighbor closest to <c>left + up - upLeft</c>.</returns>
    private static int Paeth(int left, int up, int upLeft)
    {
        var estimate = left + up - upLeft;
        var toLeft = Math.Abs(estimate - left);
        var toUp = Math.Abs(estimate - up);
        var toUpLeft = Math.Abs(estimate - upLeft);
        if (toLeft <= toUp && toLeft <= toUpLeft)
            return left;

        return toUp <= toUpLeft ? up : upLeft;
    }

    /// <summary>Writes one chunk with its length and checksum.</summary>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="type">The four-letter chunk type.</param>
    /// <param name="body">The chunk data.</param>
    private static void WriteChunk(Stream stream, string type, byte[] body)
    {
        var typeBytes = Encoding.ASCII.GetBytes(type);
        Span<byte> number = stackalloc byte[4];

        BinaryPrimitives.WriteInt32BigEndian(number, body.Length);
        stream.Write(number);
        stream.Write(typeBytes);
        stream.Write(body);

        var crc = Crc(Crc(0xFFFFFFFFu, typeBytes), body) ^ 0xFFFFFFFFu;
        BinaryPrimitives.WriteUInt32BigEndian(number, crc);
        stream.Write(number);
    }

    /// <summary>Continues a CRC-32 over more bytes.</summary>
    /// <param name="crc">The running value.</param>
    /// <param name="bytes">The bytes to add.</param>
    /// <returns>The new running value.</returns>
    private static uint Crc(uint crc, ReadOnlySpan<byte> bytes)
    {
        foreach (var value in bytes)
            crc = _crcTable[(crc ^ value) & 0xFF] ^ (crc >> 8);

        return crc;
    }

    /// <summary>Builds the CRC-32 lookup table for the polynomial PNG uses.</summary>
    /// <returns>The table.</returns>
    private static uint[] CreateCrcTable()
    {
        var table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            var c = n;
            for (var k = 0; k < 8; k++)
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;

            table[n] = c;
        }

        return table;
    }
}
