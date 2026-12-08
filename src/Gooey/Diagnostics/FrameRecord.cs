using Gooey.Rendering;

namespace Gooey.Diagnostics;

/// <summary>What one presented frame cost on each of its window's threads.</summary>
/// <param name="FrameNumber">The number of the frame, counting from <c>1</c> for the window's first frame.</param>
/// <param name="UiTime">The time the UI thread spent building the frame packet.</param>
/// <param name="UiAllocatedBytes">The bytes the UI thread allocated while building the frame packet.</param>
/// <param name="RenderTime">The time the render thread spent recording and presenting the frame, without waiting for the display.</param>
/// <param name="RenderAllocatedBytes">The bytes the render thread allocated while recording and presenting the frame.</param>
/// <param name="PresentedTimestamp">The <see cref="System.Diagnostics.Stopwatch"/> timestamp at which the render thread finished presenting the frame.</param>
/// <param name="ShapedTextElements">
/// The number of Text Elements the UI thread shaped for the frame, because their text or font changed. A Text shaped
/// earlier, because its <see cref="Text.Bounds"/> were read, is not counted.
/// </param>
/// <param name="Pictures">What the surface uploaded of pictures for the frame, and what it holds of them after it.</param>
/// <param name="Glyphs">What the frame rasterized, evicted and uploaded of glyphs, and what the Glyph Atlas holds after it.</param>
/// <param name="InputLatency">
/// The time from the platform receiving the oldest Input Event the frame contains until the render thread finished presenting the frame,
/// or <see cref="TimeSpan.Zero"/> when the frame contains no Input Event. The default is <see cref="TimeSpan.Zero"/>.
/// </param>
public readonly record struct FrameRecord(
    long FrameNumber,
    TimeSpan UiTime,
    long UiAllocatedBytes,
    TimeSpan RenderTime,
    long RenderAllocatedBytes,
    long PresentedTimestamp,
    int ShapedTextElements = 0,
    PictureStatistics Pictures = default,
    GlyphStatistics Glyphs = default,
    TimeSpan InputLatency = default);
