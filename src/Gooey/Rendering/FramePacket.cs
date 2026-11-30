namespace Gooey.Rendering;

/// <summary>Everything the render thread needs to draw one frame, built by the UI thread and never changed after (ADR-0024).</summary>
/// <remarks>
/// <para>
/// <see cref="Quads"/> points into a buffer the window owns and reuses once the render thread has finished with the
/// packet. A backend that keeps the draw list after <see cref="IGpuSurface.Render"/> returns must copy it.
/// </para>
/// </remarks>
/// <param name="FrameNumber">The number of the frame, counting from <c>1</c> for the window's first frame.</param>
/// <param name="Size">The size to present at, in physical pixels.</param>
/// <param name="ClearColor">The color the frame starts from.</param>
/// <param name="Quads">The draw list: the quads to draw over the clear color, back to front.</param>
public readonly record struct FramePacket(long FrameNumber, PixelSize Size, Color ClearColor, ReadOnlyMemory<Quad> Quads);
