namespace Gooey.Rendering;

/// <summary>One clip of a frame's draw list: the pixels the entries that name it may paint.</summary>
/// <remarks>
/// <para>
/// A quad, Glyph Run or Image quad names a clip by its index in <see cref="FramePacket.Clips"/>. Index <c>0</c> is no
/// clip, and its entry is <see cref="Unclipped"/>. A clip is the intersection of the rectangles of the clipping Elements
/// the entry is inside, so a backend tests one rectangle. Rounded corners are those of the innermost clipping Element
/// that has any: pixels outside that rounded rectangle are not painted either.
/// </para>
/// </remarks>
/// <param name="Bounds">The pixels that may be painted, in physical pixels from the top-left corner of the client area.</param>
/// <param name="CornerBounds">The rectangle that <paramref name="CornerRadius"/> rounds, in the same pixels.</param>
/// <param name="CornerRadius">The radius of every corner of <paramref name="CornerBounds"/>, where <c>0</c> leaves them square.</param>
public readonly record struct ClipRegion(Rect Bounds, Rect CornerBounds, float CornerRadius)
{
    /// <summary>Gets the clip of entries that are not clipped, which reaches further than any window.</summary>
    public static ClipRegion Unclipped { get; } = new(new Rect(-1e7f, -1e7f, 2e7f, 2e7f), new Rect(-1e7f, -1e7f, 2e7f, 2e7f), 0f);
}
