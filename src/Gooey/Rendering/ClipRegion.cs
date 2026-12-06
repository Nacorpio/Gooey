namespace Gooey.Rendering;

/// <summary>A rounded rectangle that part of a frame's draw list is drawn through: what lies outside it is not drawn.</summary>
/// <remarks>
/// <para>
/// A quad, Glyph Run or Image quad names its region by <c>Clip</c>, which is the number of the region in
/// <see cref="FramePacket.Clips"/> counted from <c>1</c>, or <c>0</c> for none. A region is already the overlap of the
/// clips of every Element the drawn one is below, so a backend applies one region to each entry. The edge of a rounded
/// region is antialiased as the edge of a quad is.
/// </para>
/// <para>
/// Where the clips of nested Elements overlap, the corners are those of the clip that sets the edges of the overlap;
/// where the edges come from both, the corners are square.
/// </para>
/// </remarks>
/// <param name="Bounds">The rectangle, in physical pixels from the top-left corner of the client area.</param>
/// <param name="CornerRadius">The radius of every corner, in physical pixels, where <c>0</c> gives square corners.</param>
public readonly record struct ClipRegion(Rect Bounds, float CornerRadius);
