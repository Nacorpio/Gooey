namespace Gooey.Rendering;

/// <summary>Everything the render thread needs to draw one frame, built by the UI thread and never changed after (ADR-0024).</summary>
/// <remarks>
/// <para>
/// <see cref="Quads"/>, <see cref="GlyphRuns"/>, <see cref="Glyphs"/> and <see cref="Damage"/> point into buffers the window owns and reuses
/// once the render thread has finished with the packet. A backend that keeps the draw list after
/// <see cref="IGpuSurface.Render"/> returns must copy it.
/// </para>
/// <para>
/// Quads and Glyph Runs are drawn back to front as one list: each Glyph Run is drawn after the first
/// <see cref="GlyphRun.QuadIndex"/> quads and before the rest.
/// </para>
/// <para>
/// The draw list is always complete. <see cref="Damage"/> says which parts of it differ from the frame before, so a
/// surface that keeps earlier pixels redraws only those; see <see cref="DamageHistory"/>.
/// </para>
/// </remarks>
/// <param name="FrameNumber">The number of the frame, counting from <c>1</c> for the window's first frame.</param>
/// <param name="Size">The size to present at, in physical pixels.</param>
/// <param name="ClearColor">The color the frame starts from.</param>
/// <param name="Quads">The draw list: the quads to draw over the clear color, back to front.</param>
/// <param name="GlyphRuns">The text draw list: the Glyph Runs, back to front, each placed among the quads by its <see cref="GlyphRun.QuadIndex"/>.</param>
/// <param name="Glyphs">The glyphs of every Glyph Run.</param>
/// <param name="Damage">
/// The Damage: regions, within <paramref name="Size"/> and not overlapping, outside of which the frame looks like the
/// packet handed to the surface before it. A frame that redraws everything has one region, the whole of
/// <paramref name="Size"/>; a frame with no visible change has none. A surface whose buffers hold nothing, because it
/// is new, was resized or lost them, draws everything whatever the Damage says.
/// </param>
public readonly record struct FramePacket(
    long FrameNumber,
    PixelSize Size,
    Color ClearColor,
    ReadOnlyMemory<Quad> Quads,
    ReadOnlyMemory<GlyphRun> GlyphRuns = default,
    ReadOnlyMemory<Glyph> Glyphs = default,
    ReadOnlyMemory<PixelRect> Damage = default);
