namespace Gooey.Rendering;

/// <summary>One entry of a frame's image draw list: a picture drawn into a rectangle with rounded corners, as one textured quad (ADR-0002).</summary>
/// <remarks>
/// <para>
/// A backend keeps one texture for each <see cref="Picture"/> that the Image quads of a packet name, however many name
/// it, copies <see cref="Pixels"/> into it when <see cref="Version"/> is newer than what it holds, and releases it at
/// the first packet that names the picture no more.
/// </para>
/// <para>
/// The picture fills the rectangle: it is scaled to it, filtered with premultiplied alpha, and blended over what is
/// below in gamma sRGB (ADR-0027).
/// </para>
/// </remarks>
/// <param name="Picture">The picture, which identifies the texture.</param>
/// <param name="Version">The version of the picture that <paramref name="Pixels"/> are.</param>
/// <param name="Pixels">
/// The pixels with premultiplied alpha, in rows from the top, as many as <see cref="Gooey.Picture.Size"/> holds. They
/// point into a buffer that is reused after the packet.
/// </param>
/// <param name="Bounds">The rectangle, in physical pixels. A rectangle with no area draws nothing.</param>
/// <param name="CornerRadius">The radius of every corner, in physical pixels, where <c>0</c> draws square corners.</param>
/// <param name="QuadIndex">The number of quads of the draw list drawn before the Image quad.</param>
/// <param name="GlyphRunIndex">The number of Glyph Runs of the draw list drawn before the Image quad.</param>
/// <param name="Clip">The number of the <see cref="ClipRegion"/> in <see cref="FramePacket.Clips"/> the Image quad is drawn through, counted from <c>1</c>, or <c>0</c> for none.</param>
public readonly record struct ImageQuad(
    Picture Picture,
    long Version,
    ReadOnlyMemory<Rgba32> Pixels,
    Rect Bounds,
    float CornerRadius,
    int QuadIndex,
    int GlyphRunIndex,
    int Clip = 0)
{
    /// <summary>Gets the pixels of the window the Image quad may paint: those of its rectangle, and one around it that its antialiased edge may reach.</summary>
    public PixelRect Coverage => PixelRect.Covering(Bounds, 1);
}
