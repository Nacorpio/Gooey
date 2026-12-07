using Gooey.Rendering;

namespace Gooey;

/// <content>The Image quads, and the pixels of pictures they read.</content>
internal sealed partial class DrawListBuffer
{
    /// <summary>Gets the number of Image quads written since the pictures were last released.</summary>
    public int ImageCount => _heldCount;

    /// <summary>The pixels each Image quad reads, held until the buffer is written again, at least <see cref="_heldCount"/> long.</summary>
    private (Picture Picture, PictureBuffer Pixels)[] _held = [];

    /// <summary>The number of entries of <see cref="_held"/> in use.</summary>
    private int _heldCount;

    /// <summary>Gets the Image quads.</summary>
    public ImageQuad[] Images { get; private set; } = [];

    /// <summary>Grows the arrays to hold a number of Image quads, doubling an array that is too short.</summary>
    /// <param name="images">The number of Image quads.</param>
    public void ReserveImages(int images)
    {
        if (Images.Length >= images)
            return;

        var capacity = Math.Max(images, Images.Length * 2);

        // The render thread may still read the old array of quads, which keeps its pixels held, so only the holds move over.
        Images = new ImageQuad[capacity];
        Array.Resize(ref _held, capacity);
    }

    /// <summary>Writes the next Image quad, holding the current pixels of its picture.</summary>
    /// <param name="picture">The picture.</param>
    /// <param name="bounds">The rectangle, in physical pixels.</param>
    /// <param name="cornerRadius">The radius of every corner, in physical pixels.</param>
    /// <param name="quadIndex">The number of quads drawn before it.</param>
    /// <param name="glyphRunIndex">The number of Glyph Runs drawn before it.</param>
    /// <param name="clipIndex">The index of the clip it is drawn within.</param>
    /// <returns>The version of the pixels held.</returns>
    public long AddImage(Picture picture, Rect bounds, float cornerRadius, int quadIndex, int glyphRunIndex, int clipIndex)
    {
        var pixels = picture.Hold();
        Images[_heldCount] = new ImageQuad(picture, pixels.Version, pixels.Pixels, bounds, cornerRadius, quadIndex, glyphRunIndex, clipIndex);
        _held[_heldCount++] = (picture, pixels);

        return pixels.Version;
    }

    /// <summary>Lets go of every held pixel, before the buffer is written again, which no other thread may then be reading.</summary>
    public void ReleasePictures()
    {
        for (var i = 0; i < _heldCount; i++)
        {
            _held[i].Picture.Release(_held[i].Pixels);
            _held[i] = default;
        }

        _heldCount = 0;
    }
}
