using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;

namespace Gooey.Rendering.D3D12;

/// <summary>Redraws regions of a render target from a frame's draw list, back to front: its quads, its Glyph Runs and its Image quads, each where its Element is.</summary>
/// <remarks>
/// <para>
/// Each region is cleared and drawn within a scissor, and only the quads, Glyph Runs and Image quads that reach a region
/// are uploaded, so a small redraw of a large draw list costs little. Pixels outside the regions keep what the target held.
/// </para>
/// <para>
/// For each frame a surface calls <see cref="BeginFrame"/>, and <see cref="ReleaseRetired"/> once the GPU is idle if it
/// asks to, then <see cref="Draw"/>, and after submitting the frame <see cref="ReleaseStaging"/> once it has finished if
/// <see cref="HasStagingToRelease"/> says so. The renderer of Images is created by the first frame that has one.
/// </para>
/// <para>
/// A surface uses one slot per frame in flight and must only draw into a slot whose previous frame the GPU has
/// finished. Quads and Images are drawn through the plain view of the render target and glyphs through its <c>_SRGB</c> view.
/// </para>
/// <para>
/// A frame that needs more glyphs than the Glyph Atlas holds is drawn in several passes, each of which draws the
/// regions as far as the glyphs prepared so far reach, so everything stays back to front.
/// </para>
/// </remarks>
/// <param name="device">The device that creates and owns every GPU object of the renderer.</param>
/// <param name="format">The format of the render target views quads are drawn into.</param>
/// <param name="srgbFormat">The <c>_SRGB</c> format of the render target views glyphs are drawn into.</param>
/// <param name="slotCount">The number of frames that may be in flight at once.</param>
/// <param name="eviction">Picks the glyphs that leave the Glyph Atlas when it is full.</param>
internal sealed unsafe class DrawListRenderer(ID3D12Device* device, DXGI_FORMAT format, DXGI_FORMAT srgbFormat, int slotCount, IGlyphEvictionStrategy eviction)
    : IDisposable
{
    /// <summary>Draws the quads.</summary>
    private readonly QuadRenderer _quads = new(device, format, slotCount);

    /// <summary>Draws the Glyph Runs.</summary>
    private readonly GlyphRenderer _glyphs = new(device, srgbFormat, slotCount, eviction);

    /// <summary>Holds the clips of each frame for the pixel shaders.</summary>
    private readonly ClipBuffer _clips = new(device, slotCount);

    /// <summary>The Glyph Runs that reach a region, each placed among the uploaded quads, reused from frame to frame.</summary>
    private GlyphRun[] _runs = new GlyphRun[32];

    /// <summary>The Image quads that reach a region, each placed among the uploaded quads and kept runs, reused from frame to frame.</summary>
    private ImageQuad[] _keptImages = [];

    /// <summary>Draws the Image quads, or <see langword="null"/> before a frame had one.</summary>
    private ImageRenderer? _images;

    /// <summary>The device.</summary>
    private readonly ID3D12Device* _device = device;

    /// <summary>The format of the render target views quads and Images are drawn into.</summary>
    private readonly DXGI_FORMAT _format = format;

    /// <summary>The number of frames that may be in flight at once.</summary>
    private readonly int _slotCount = slotCount;

    /// <summary>Gets what is held of pictures, and what the last frame uploaded of them.</summary>
    public PictureStatistics Pictures => _images?.Textures.Statistics ?? default;

    /// <summary>Gets what the Glyph Atlas holds, and what the last frame did to it.</summary>
    public GlyphStatistics Glyphs => _glyphs.Statistics;

    /// <summary>Starts a frame, letting go of the textures of pictures it names no more.</summary>
    /// <param name="slot">The slot whose upload buffers the GPU has finished reading.</param>
    /// <param name="packet">The frame.</param>
    /// <returns><see langword="true"/> when <see cref="ReleaseRetired"/> must be called before <see cref="Draw"/>.</returns>
    public bool BeginFrame(int slot, in FramePacket packet)
    {
        _glyphs.BeginFrame(slot);
        if (_images is null)
        {
            if (packet.Images.IsEmpty)
                return false;

            _images = new ImageRenderer(_device, _format, _slotCount);
        }

        // Room for every Image is made whatever the regions, as for the runs.
        if (_keptImages.Length < packet.Images.Length)
            _keptImages = new ImageQuad[Math.Max(packet.Images.Length, _keptImages.Length * 2)];

        return _images.BeginFrame(slot, packet.Images.Span);
    }

    /// <summary>Releases the textures let go of. The GPU must have finished every frame submitted so far.</summary>
    public void ReleaseRetired() => _images?.Textures.ReleaseRetired();

    /// <summary>Gets whether upload memory of the frame last drawn is to be released.</summary>
    /// <param name="slot">The slot of the frame.</param>
    /// <returns><see langword="true"/> when <see cref="ReleaseStaging"/> should be called once the GPU has finished the frame.</returns>
    public bool HasStagingToRelease(int slot) => _glyphs.HasStagingToRelease(slot) || (_images?.Textures.HasStagingToRelease(slot) ?? false);

    /// <summary>Releases upload memory that grew large for new textures or glyphs. The GPU must have finished the frame of the slot.</summary>
    /// <param name="slot">The slot.</param>
    public void ReleaseStaging(int slot)
    {
        _glyphs.ReleaseStaging(slot);
        _images?.Textures.ReleaseStaging(slot);
    }

    /// <summary>Records the redraw of regions of a frame into a command list.</summary>
    /// <param name="list">The command list, open for recording.</param>
    /// <param name="target">The render target view, in the render target state.</param>
    /// <param name="srgbTarget">The <c>_SRGB</c> view of the same render target.</param>
    /// <param name="size">The size of the render target, in physical pixels.</param>
    /// <param name="slot">The slot whose upload buffers the GPU has finished reading.</param>
    /// <param name="packet">The frame.</param>
    /// <param name="regions">The regions to redraw, within the render target and not overlapping.</param>
    public void Draw(ID3D12GraphicsCommandList* list, D3D12_CPU_DESCRIPTOR_HANDLE target, D3D12_CPU_DESCRIPTOR_HANDLE srgbTarget,
        PixelSize size, int slot, in FramePacket packet, ReadOnlySpan<PixelRect> regions)
    {
        // Room for every run is made whatever the regions, so a later frame that redraws more of them allocates nothing.
        if (_runs.Length < packet.GlyphRuns.Length)
            _runs = new GlyphRun[Math.Max(packet.GlyphRuns.Length, _runs.Length * 2)];

        if (regions.IsEmpty)
            return;

        // A frame with no clips draws with pixel shaders that do not read any, which costs it nothing.
        var clips = packet.Clips.IsEmpty ? 0UL : _clips.Upload(slot, packet.Clips.Span);
        _quads.ClipAddress = clips;
        _glyphs.ClipAddress = clips;
        if (_images is not null)
            _images.ClipAddress = clips;

        var everything = regions.Length == 1 && regions[0] == new PixelRect(0, 0, size.Width, size.Height);
        var (quadCount, runCount, imageCount) = Upload(slot, packet, regions, everything);
        var runs = new ReadOnlySpan<GlyphRun>(_runs, 0, runCount);
        var images = new ReadOnlySpan<ImageQuad>(_keptImages, 0, imageCount);
        if (!images.IsEmpty)
            _images!.Prepare(list, slot, images);

        var color = stackalloc float[4] { packet.ClearColor.R, packet.ClearColor.G, packet.ClearColor.B, packet.ClearColor.A };
        foreach (var region in regions)
        {
            var scissor = new RECT(region.X, region.Y, region.Right, region.Bottom);
            list->ClearRenderTargetView(target, color, 1, &scissor);
        }

        var cursor = default(GlyphCursor);
        var from = default(Position);
        bool isLast;
        do
        {
            isLast = _glyphs.Prepare(list, slot, runs, packet.Glyphs.Span, ref cursor);
            var to = isLast ? new Position(quadCount, runs.Length, images.Length) : Through(cursor.Run, runs, images);
            foreach (var region in regions)
                DrawInOrder(list, target, srgbTarget, size, new RECT(region.X, region.Y, region.Right, region.Bottom), slot, runs, images, from, to);

            // The run the pass ended in has glyphs left, so the next pass begins with it.
            from = to with { Runs = cursor.Run };
        }
        while (!isLast);

        // The pictures and pixels of the frame are not kept past it.
        Array.Clear(_keptImages, 0, imageCount);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _clips.Dispose();
        _images?.Dispose();
        _glyphs.Dispose();
        _quads.Dispose();
    }

    /// <summary>Uploads the quads that reach a region, and keeps the Glyph Runs and Image quads that do.</summary>
    /// <param name="slot">The slot.</param>
    /// <param name="packet">The frame.</param>
    /// <param name="regions">The regions to redraw.</param>
    /// <param name="everything">Whether the regions are the whole target, so no quad or run is left out.</param>
    /// <returns>The number of quads uploaded, of Glyph Runs kept in <see cref="_runs"/> and of Image quads kept in <see cref="_keptImages"/>.</returns>
    private (int Quads, int Runs, int Images) Upload(int slot, in FramePacket packet, ReadOnlySpan<PixelRect> regions, bool everything)
    {
        var quads = packet.Quads.Span;
        var runs = packet.GlyphRuns.Span;
        var images = packet.Images.Span;
        _quads.Reserve(slot, quads.Length);
        if (everything && images.IsEmpty)
        {
            _quads.Upload(slot, quads);
            runs.CopyTo(_runs);

            return (quads.Length, runs.Length, 0);
        }

        var next = 0;
        var kept = 0;
        var run = 0;
        var keptRuns = 0;
        var keptImages = 0;
        foreach (ref readonly var image in images)
        {
            for (; run < image.GlyphRunIndex; run++)
                keptRuns = KeepRun(slot, runs[run], quads, ref next, ref kept, keptRuns, regions);

            for (; next < image.QuadIndex; next++)
                kept = UploadIfReached(slot, kept, quads[next], regions);

            // An Image with no area draws nothing, but its rounded edge would still be shaded.
            if (image.Bounds.Width > 0f && image.Bounds.Height > 0f && Reaches(image.Coverage, regions))
                _keptImages[keptImages++] = image with { QuadIndex = kept, GlyphRunIndex = keptRuns };
        }

        for (; run < runs.Length; run++)
            keptRuns = KeepRun(slot, runs[run], quads, ref next, ref kept, keptRuns, regions);

        for (; next < quads.Length; next++)
            kept = UploadIfReached(slot, kept, quads[next], regions);

        return (kept, keptRuns, keptImages);
    }

    /// <summary>Uploads the quads before a Glyph Run, and keeps the run if it reaches a region.</summary>
    /// <param name="slot">The slot.</param>
    /// <param name="run">The run.</param>
    /// <param name="quads">The quads of the frame.</param>
    /// <param name="next">The first quad of the frame not looked at yet.</param>
    /// <param name="kept">The number of quads uploaded.</param>
    /// <param name="keptRuns">The number of runs kept so far.</param>
    /// <param name="regions">The regions to redraw.</param>
    /// <returns>The number of runs kept now.</returns>
    private int KeepRun(int slot, in GlyphRun run, ReadOnlySpan<Quad> quads, ref int next, ref int kept, int keptRuns, ReadOnlySpan<PixelRect> regions)
    {
        for (; next < run.QuadIndex; next++)
            kept = UploadIfReached(slot, kept, quads[next], regions);

        if (!Reaches(run.Bounds, regions))
            return keptRuns;

        _runs[keptRuns] = run with { QuadIndex = kept };

        return keptRuns + 1;
    }

    /// <summary>Uploads a quad if it reaches a region.</summary>
    /// <param name="slot">The slot.</param>
    /// <param name="count">The number of quads uploaded so far.</param>
    /// <param name="quad">The quad.</param>
    /// <param name="regions">The regions to redraw.</param>
    /// <returns>The number of quads uploaded now.</returns>
    private int UploadIfReached(int slot, int count, in Quad quad, ReadOnlySpan<PixelRect> regions)
    {
        if (!Reaches(quad.Coverage, regions))
            return count;

        _quads.Upload(slot, count, quad);

        return count + 1;
    }

    /// <summary>Gets whether pixels reach any region.</summary>
    /// <param name="pixels">The pixels.</param>
    /// <param name="regions">The regions.</param>
    /// <returns><see langword="true"/> when they share a pixel with a region.</returns>
    private static bool Reaches(PixelRect pixels, ReadOnlySpan<PixelRect> regions)
    {
        foreach (var region in regions)
        {
            if (region.Intersects(pixels))
                return true;
        }

        return false;
    }

    /// <summary>Gets how far the draw list can be drawn when a pass has prepared a Glyph Run in part.</summary>
    /// <param name="run">The index of the run prepared in part.</param>
    /// <param name="runs">The Glyph Runs kept.</param>
    /// <param name="images">The Image quads kept.</param>
    /// <returns>The position just after the run, with everything below it before it.</returns>
    private static Position Through(int run, ReadOnlySpan<GlyphRun> runs, ReadOnlySpan<ImageQuad> images)
    {
        var image = 0;
        while (image < images.Length && images[image].GlyphRunIndex <= run)
            image++;

        return new Position(runs[run].QuadIndex, run + 1, image);
    }

    /// <summary>Records the draw calls of a stretch of the uploaded draw list, within a scissor.</summary>
    /// <param name="list">The command list, open for recording.</param>
    /// <param name="target">The render target view.</param>
    /// <param name="srgbTarget">The <c>_SRGB</c> view of the same render target.</param>
    /// <param name="size">The size of the render target, in physical pixels.</param>
    /// <param name="scissor">The pixels that may be drawn.</param>
    /// <param name="slot">The slot.</param>
    /// <param name="runs">The Glyph Runs kept.</param>
    /// <param name="images">The Image quads prepared.</param>
    /// <param name="from">Where the stretch begins.</param>
    /// <param name="to">Where it ends.</param>
    private void DrawInOrder(ID3D12GraphicsCommandList* list, D3D12_CPU_DESCRIPTOR_HANDLE target, D3D12_CPU_DESCRIPTOR_HANDLE srgbTarget,
        PixelSize size, RECT scissor, int slot, ReadOnlySpan<GlyphRun> runs, ReadOnlySpan<ImageQuad> images, Position from, Position to)
    {
        var drawn = from.Quads;
        var run = from.Runs;
        var image = from.Images;
        while (image < to.Images)
        {
            var quadsBefore = images[image].QuadIndex;
            var runsBefore = images[image].GlyphRunIndex;
            DrawThrough(list, target, srgbTarget, size, scissor, slot, runs, ref drawn, ref run, quadsBefore, runsBefore);

            var end = image + 1;
            while (end < to.Images && images[end].QuadIndex == quadsBefore && images[end].GlyphRunIndex == runsBefore)
                end++;

            _images!.Draw(list, target, size, scissor, slot, images, image, end - image);
            image = end;
        }

        DrawThrough(list, target, srgbTarget, size, scissor, slot, runs, ref drawn, ref run, to.Quads, to.Runs);
    }

    /// <summary>Records the draw calls of the quads and Glyph Runs from those drawn so far up to an end.</summary>
    /// <param name="list">The command list, open for recording.</param>
    /// <param name="target">The render target view.</param>
    /// <param name="srgbTarget">The <c>_SRGB</c> view of the same render target.</param>
    /// <param name="size">The size of the render target, in physical pixels.</param>
    /// <param name="scissor">The pixels that may be drawn.</param>
    /// <param name="slot">The slot.</param>
    /// <param name="runs">The Glyph Runs prepared.</param>
    /// <param name="drawn">The number of quads drawn.</param>
    /// <param name="run">The number of Glyph Runs drawn.</param>
    /// <param name="quadEnd">The number of quads drawn afterwards.</param>
    /// <param name="runEnd">The number of Glyph Runs drawn afterwards.</param>
    private void DrawThrough(ID3D12GraphicsCommandList* list, D3D12_CPU_DESCRIPTOR_HANDLE target, D3D12_CPU_DESCRIPTOR_HANDLE srgbTarget,
        PixelSize size, RECT scissor, int slot, ReadOnlySpan<GlyphRun> runs, ref int drawn, ref int run, int quadEnd, int runEnd)
    {
        while (run < runEnd)
        {
            var before = runs[run].QuadIndex;
            if (before > drawn)
            {
                _quads.Draw(list, target, size, scissor, slot, drawn, before - drawn);
                drawn = before;
            }

            // Runs with no quad between them are contiguous in the glyph buffer, so they draw as one call.
            var end = run + 1;
            while (end < runEnd && runs[end].QuadIndex == before)
                end++;

            _glyphs.Draw(list, srgbTarget, size, scissor, slot, run, end - run);
            run = end;
        }

        if (drawn < quadEnd)
        {
            _quads.Draw(list, target, size, scissor, slot, drawn, quadEnd - drawn);
            drawn = quadEnd;
        }
    }

    /// <summary>A place in the draw list: how many of each kind come before it.</summary>
    /// <param name="Quads">The number of quads.</param>
    /// <param name="Runs">The number of Glyph Runs.</param>
    /// <param name="Images">The number of Image quads.</param>
    private readonly record struct Position(int Quads, int Runs, int Images);
}
