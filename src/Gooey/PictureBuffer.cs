using Gooey.Rendering;

namespace Gooey;

/// <summary>One buffer of the pixels of a <see cref="Picture"/>, reused once no draw list reads it.</summary>
/// <param name="length">The number of pixels it holds.</param>
internal sealed class PictureBuffer(int length)
{
    /// <summary>Gets the pixels, with premultiplied alpha, in rows from the top.</summary>
    public Rgba32[] Pixels { get; } = new Rgba32[length];

    /// <summary>Gets or sets the version of the picture the pixels are. The default is <c>0</c>.</summary>
    public long Version { get; set; }

    /// <summary>Gets or sets the number of draw list entries that read the pixels. The default is <c>0</c>.</summary>
    public int Holders { get; set; }
}
