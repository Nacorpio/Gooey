namespace Gooey.Rendering;

/// <summary>What a backend surface holds of its Glyph Atlas, and what its last frame did to it.</summary>
/// <remarks>
/// <para>
/// A surface reports it through <see cref="IGpuSurface.Glyphs"/>, and each frame keeps it in
/// <see cref="Diagnostics.FrameRecord.Glyphs"/>. A frame whose glyphs are all in the atlas rasterizes, evicts and
/// uploads nothing.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var frames = new FrameRecord[1];
/// window.Timeline.CopyRecent(frames);
/// Console.WriteLine($"{frames[0].Glyphs.Rasterized} glyphs rasterized, {frames[0].Glyphs.Evicted} evicted");
/// </code>
/// </example>
/// <param name="Rasterized">The number of glyph pictures the frame rasterized into the atlas.</param>
/// <param name="Evicted">The number of glyph pictures that left the atlas during the frame to make room.</param>
/// <param name="UploadedBytes">The bytes of atlas pixels the frame copied to the GPU.</param>
/// <param name="ExtraPasses">
/// The number of times the frame drew what it had prepared before it could prepare the rest, because it needed more
/// glyphs than the atlas holds. It is <c>0</c> for any other frame.
/// </param>
/// <param name="Pages">The number of pages the atlas has after the frame.</param>
/// <param name="TextureBytes">The bytes of pixels those pages hold.</param>
/// <param name="UploadHash">Probe.</param>
/// <param name="InstanceHash">Probe.</param>
/// <param name="StagingBytes">The bytes of memory the surface keeps after the frame to upload glyphs through.</param>
public readonly record struct GlyphStatistics(int Rasterized, int Evicted, long UploadedBytes, int ExtraPasses, int Pages, long TextureBytes, long StagingBytes, long UploadHash = 0, long InstanceHash = 0);
