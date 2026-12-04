namespace Gooey.Rendering;

/// <summary>What a backend surface holds of the pictures that Images show, and what its last frame uploaded of them.</summary>
/// <remarks>
/// <para>
/// A surface reports it through <see cref="IGpuSurface.Pictures"/>, and each frame keeps it in
/// <see cref="Diagnostics.FrameRecord.Pictures"/>. Sizes count the pixels and the buffers the surface asked for, not
/// the padding a driver adds.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var frames = new FrameRecord[1];
/// window.Timeline.CopyRecent(frames);
/// Console.WriteLine($"{frames[0].Pictures.Textures} textures, {frames[0].Pictures.TextureBytes} bytes");
/// </code>
/// </example>
/// <param name="Uploads">The number of pictures whose pixels the frame copied to the GPU.</param>
/// <param name="UploadedBytes">The bytes of pixels the frame copied, including smaller levels made for scaled-down drawing.</param>
/// <param name="Textures">The number of pictures the surface holds a texture of after the frame.</param>
/// <param name="TextureBytes">The bytes of pixels those textures hold, including their smaller levels.</param>
/// <param name="StagingBytes">The bytes of memory the surface keeps after the frame to upload pictures through.</param>
public readonly record struct PictureStatistics(int Uploads, long UploadedBytes, int Textures, long TextureBytes, long StagingBytes);
