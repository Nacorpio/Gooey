namespace Gooey.Rendering;

/// <summary>Everything the render thread needs to draw one frame, built by the UI thread and never changed after (ADR-0024).</summary>
/// <param name="FrameNumber">The number of the frame, counting from <c>1</c> for the window's first frame.</param>
/// <param name="Size">The size to present at, in physical pixels.</param>
/// <param name="ClearColor">The color the frame starts from.</param>
public readonly record struct FramePacket(long FrameNumber, PixelSize Size, Color ClearColor);
