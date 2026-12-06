namespace Gooey.Rendering;

/// <summary>One entry of a frame's draw list: a filled rectangle with rounded corners, which the GPU draws as one instanced quad (ADR-0002).</summary>
/// <param name="Bounds">The rectangle, in physical pixels from the top-left corner of the client area.</param>
/// <param name="Color">The fill color, blended over what is below it with straight alpha in gamma sRGB (ADR-0027).</param>
/// <param name="CornerRadius">The radius of every corner, in physical pixels, where <c>0</c> draws square corners.</param>
/// <param name="Clip">The number of the <see cref="ClipRegion"/> in <see cref="FramePacket.Clips"/> the quad is drawn through, counted from <c>1</c>, or <c>0</c> for none.</param>
public readonly record struct Quad(Rect Bounds, Color Color, float CornerRadius, int Clip = 0)
{
    /// <summary>Gets the pixels the quad may paint: those of its rectangle, and one around it that its antialiased edge may reach.</summary>
    public PixelRect Coverage => PixelRect.Covering(Bounds, 1);
}
