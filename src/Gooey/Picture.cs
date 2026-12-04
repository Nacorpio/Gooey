using Gooey.Rendering;

namespace Gooey;

/// <summary>The pixels of a still picture, which any number of <see cref="Image"/> Elements show and a backend uploads to the GPU once.</summary>
/// <remarks>
/// <para>
/// A picture is made from pixels the app gives, or decoded from an encoded file by an
/// <see cref="Platform.IPictureDecoder"/>. It keeps its pixels with premultiplied alpha in gamma-encoded sRGB, so scaling
/// never mixes in the color of a transparent pixel.
/// </para>
/// <para>
/// A window uploads a picture to its GPU when an Image first shows it, shares the upload between all its Images of that
/// picture, and releases the GPU memory when the last of them is gone. The picture itself stays in memory until nothing
/// refers to it.
/// </para>
/// <para>
/// <see cref="SetPixels"/> replaces the pixels, for example with the next frame of a clip. Every window that shows the
/// picture then presents a frame that redraws its Images, and uploads this picture alone again. It may be called from
/// any thread, and allocates nothing once the picture has been replaced a few times.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var pixels = new Rgba32[64 * 64];
/// Array.Fill(pixels, new Rgba32(51, 102, 204, 255));
/// var picture = new Picture(new PixelSize(64, 64), pixels);
///
/// window.AddImage(new Rect(8f, 8f, 64f, 64f), picture, cornerRadius: 8f);
/// picture.SetPixels(pixels);
/// </code>
/// </example>
public sealed class Picture
{
    /// <summary>The largest width or height of a picture, in pixels, which is the largest texture of the GPU APIs Gooey uses.</summary>
    public const int MaxDimension = 16384;

    /// <summary>Guards the pixels and the watchers, which windows and the threads that replace pixels share.</summary>
    private readonly Lock _gate = new();

    /// <summary>The buffers that hold neither the current pixels nor any a draw list still reads. Guarded by <see cref="_gate"/>.</summary>
    private readonly Stack<PictureBuffer> _free = new(4);

    /// <summary>The windows that show the picture, as what each runs when the pixels change. Guarded by <see cref="_gate"/>.</summary>
    private readonly List<Action> _watchers = [];

    /// <summary>The current pixels. Guarded by <see cref="_gate"/>.</summary>
    private PictureBuffer _current;

    /// <summary>Creates a picture from its pixels, which are copied.</summary>
    /// <param name="size">The width and height, in pixels, each from <c>1</c> to <see cref="MaxDimension"/>.</param>
    /// <param name="pixels">The pixels in rows from the top-left corner, in gamma-encoded sRGB with straight alpha.</param>
    /// <exception cref="ArgumentOutOfRangeException">The width or height of <paramref name="size"/> is less than <c>1</c> or more than <see cref="MaxDimension"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="pixels"/> does not hold exactly one pixel for each of <paramref name="size"/>.</exception>
    public Picture(PixelSize size, ReadOnlySpan<Rgba32> pixels)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size.Width, nameof(size));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size.Height, nameof(size));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(size.Width, MaxDimension, nameof(size));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(size.Height, MaxDimension, nameof(size));

        Size = size;
        VerifyLength(pixels);

        _current = new PictureBuffer(pixels.Length) { Version = 1 };
        Premultiply(pixels, _current.Pixels);
    }

    /// <summary>Gets the width and height, in pixels, which never change.</summary>
    public PixelSize Size { get; }

    /// <summary>Gets the version of the pixels, which is <c>1</c> at first and one higher after each <see cref="SetPixels"/>.</summary>
    public long Version
    {
        get
        {
            lock (_gate)
                return _current.Version;
        }
    }

    /// <summary>Replaces the pixels, which are copied, and has every window that shows the picture redraw it.</summary>
    /// <param name="pixels">The pixels in rows from the top-left corner, in gamma-encoded sRGB with straight alpha, as many as the picture holds.</param>
    /// <exception cref="ArgumentException"><paramref name="pixels"/> does not hold exactly one pixel for each of <see cref="Size"/>.</exception>
    public void SetPixels(ReadOnlySpan<Rgba32> pixels)
    {
        VerifyLength(pixels);

        lock (_gate)
        {
            // Pixels a draw list still reads stay as they are, so the new ones go into another buffer.
            var target = _current.Holders == 0 ? _current : _free.TryPop(out var free) ? free : new PictureBuffer(pixels.Length);
            var version = _current.Version + 1;
            Premultiply(pixels, target.Pixels);
            target.Version = version;
            _current = target;

            // The lock is held, so a window that has stopped watching is never called again.
            foreach (var watcher in _watchers)
                watcher();
        }
    }

    /// <summary>Keeps the current pixels unchanged until they are released.</summary>
    /// <returns>The pixels.</returns>
    internal PictureBuffer Hold()
    {
        lock (_gate)
        {
            _current.Holders++;

            return _current;
        }
    }

    /// <summary>Lets go of pixels that were held.</summary>
    /// <param name="buffer">The pixels, from <see cref="Hold"/>.</param>
    internal void Release(PictureBuffer buffer)
    {
        lock (_gate)
        {
            if (--buffer.Holders == 0 && buffer != _current)
                _free.Push(buffer);
        }
    }

    /// <summary>Runs an action after each change of the pixels, on the thread that made it.</summary>
    /// <param name="changed">The action, which must be quick and must not call back into the picture from another thread.</param>
    internal void Watch(Action changed)
    {
        lock (_gate)
            _watchers.Add(changed);
    }

    /// <summary>Stops running an action after changes of the pixels.</summary>
    /// <param name="changed">The action given to <see cref="Watch"/>.</param>
    internal void Unwatch(Action changed)
    {
        lock (_gate)
            _watchers.Remove(changed);
    }

    /// <summary>Copies pixels with straight alpha into pixels with premultiplied alpha.</summary>
    /// <param name="source">The straight pixels.</param>
    /// <param name="destination">The premultiplied pixels, as long as <paramref name="source"/>.</param>
    private static void Premultiply(ReadOnlySpan<Rgba32> source, Span<Rgba32> destination)
    {
        for (var i = 0; i < source.Length; i++)
        {
            var pixel = source[i];
            destination[i] = pixel.A == 255
                ? pixel
                : new Rgba32(Multiply(pixel.R, pixel.A), Multiply(pixel.G, pixel.A), Multiply(pixel.B, pixel.A), pixel.A);
        }
    }

    /// <summary>Multiplies a channel by an opacity, rounding to the nearest value.</summary>
    /// <param name="channel">The channel.</param>
    /// <param name="alpha">The opacity, where <c>255</c> keeps the channel as it is.</param>
    /// <returns>The product.</returns>
    private static byte Multiply(byte channel, byte alpha) => (byte)(((channel * alpha) + 127) / 255);

    /// <summary>Throws unless pixels fill the picture exactly.</summary>
    /// <param name="pixels">The pixels.</param>
    /// <exception cref="ArgumentException"><paramref name="pixels"/> does not hold exactly one pixel for each of <see cref="Size"/>.</exception>
    private void VerifyLength(ReadOnlySpan<Rgba32> pixels)
    {
        if (pixels.Length != Size.Width * Size.Height)
            throw new ArgumentException($"A picture of {Size.Width} by {Size.Height} pixels needs {Size.Width * Size.Height} pixels, not {pixels.Length}.", nameof(pixels));
    }
}
