namespace Gooey.Rendering;

/// <summary>Everything the render thread needs to draw one frame, built by the UI thread and never changed after (ADR-0024).</summary>
/// <remarks>
/// <para>
/// <see cref="Quads"/>, <see cref="GlyphRuns"/> and <see cref="Glyphs"/> point into buffers the window owns and reuses
/// once the render thread has finished with the packet. A backend that keeps the draw list after
/// <see cref="IGpuSurface.Render"/> returns must copy it.
/// </para>
/// <para>
/// Quads and Glyph Runs are drawn back to front as one list: each Glyph Run is drawn after the first
/// <see cref="GlyphRun.QuadIndex"/> quads and before the rest.
/// </para>
/// </remarks>
/// <param name="FrameNumber">The number of the frame, counting from <c>1</c> for the window's first frame.</param>
/// <param name="Size">The size to present at, in physical pixels.</param>
/// <param name="ClearColor">The color the frame starts from.</param>
/// <param name="Quads">The draw list: the quads to draw over the clear color, back to front.</param>
/// <param name="GlyphRuns">The text draw list: the Glyph Runs, back to front, each placed among the quads by its <see cref="GlyphRun.QuadIndex"/>.</param>
/// <param name="Glyphs">The glyphs of every Glyph Run.</param>
public readonly record struct FramePacket(
    long FrameNumber,
    PixelSize Size,
    Color ClearColor,
    ReadOnlyMemory<Quad> Quads,
    ReadOnlyMemory<GlyphRun> GlyphRuns = default,
    ReadOnlyMemory<Glyph> Glyphs = default);
