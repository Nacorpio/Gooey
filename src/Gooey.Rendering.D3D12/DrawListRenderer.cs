using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;

namespace Gooey.Rendering.D3D12;

/// <summary>Redraws regions of a render target from a frame's draw list, back to front: its quads and its Glyph Runs, each run among the quads where its Element is.</summary>
/// <remarks>
/// <para>
/// Each region is cleared and drawn within a scissor, and only the quads and Glyph Runs that reach a region are
/// uploaded, so a small redraw of a large draw list costs little. Pixels outside the regions keep what the target held.
/// </para>
/// <para>
/// A surface uses one slot per frame in flight and must only draw into a slot whose previous frame the GPU has
/// finished. Quads are drawn through the plain view of the render target and glyphs through its <c>_SRGB</c> view.
/// </para>
/// </remarks>
/// <param name="device">The device that creates and owns every GPU object of the renderer.</param>
/// <param name="format">The format of the render target views quads are drawn into.</param>
/// <param name="srgbFormat">The <c>_SRGB</c> format of the render target views glyphs are drawn into.</param>
/// <param name="slotCount">The number of frames that may be in flight at once.</param>
internal sealed unsafe class DrawListRenderer(ID3D12Device* device, DXGI_FORMAT format, DXGI_FORMAT srgbFormat, int slotCount) : IDisposable
{
    /// <summary>Draws the quads.</summary>
    private readonly QuadRenderer _quads = new(device, format, slotCount);

    /// <summary>Draws the Glyph Runs.</summary>
    private readonly GlyphRenderer _glyphs = new(device, srgbFormat, slotCount);

    /// <summary>The Glyph Runs that reach a region, each placed among the uploaded quads, reused from frame to frame.</summary>
    private GlyphRun[] _runs = new GlyphRun[32];

    /// <summary>Records the redraw of regions of a frame into a command list.</summary>
    /// <param name="list">The command list, open for recording.</param>
    /// <param name="target">The render target view, in the render target state.</param>
    /// <param name="srgbTarget">The <c>_SRGB</c> view of the same render target.</param>
    /// <param name="size">The size of the render target, in physical pixels.</param>
    /// <param name="slot">The slot whose upload buffers the GPU has finished reading.</param>
    /// <param name="packet">The frame.</param>
    /// <param name="regions">The regions to redraw, within the render target and not overlapping.</param>
    /// <exception cref="InvalidOperationException">The Glyph Atlas has no room left for a new glyph.</exception>
    public void Draw(ID3D12GraphicsCommandList* list, D3D12_CPU_DESCRIPTOR_HANDLE target, D3D12_CPU_DESCRIPTOR_HANDLE srgbTarget,
        PixelSize size, int slot, in FramePacket packet, ReadOnlySpan<PixelRect> regions)
    {
        // Room for every run is made whatever the regions, so a later frame that redraws more of them allocates nothing.
        if (_runs.Length < packet.GlyphRuns.Length)
            _runs = new GlyphRun[Math.Max(packet.GlyphRuns.Length, _runs.Length * 2)];

        if (regions.IsEmpty)
            return;

        var everything = regions.Length == 1 && regions[0] == new PixelRect(0, 0, size.Width, size.Height);
        var (quadCount, runCount) = Upload(slot, packet, regions, everything);
        var runs = new ReadOnlySpan<GlyphRun>(_runs, 0, runCount);
        _glyphs.Prepare(list, slot, runs, packet.Glyphs.Span);

        var color = stackalloc float[4] { packet.ClearColor.R, packet.ClearColor.G, packet.ClearColor.B, packet.ClearColor.A };
        foreach (var region in regions)
        {
            var scissor = new RECT(region.X, region.Y, region.Right, region.Bottom);
            list->ClearRenderTargetView(target, color, 1, &scissor);
            DrawInOrder(list, target, srgbTarget, size, scissor, slot, quadCount, runs);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _glyphs.Dispose();
        _quads.Dispose();
    }

    /// <summary>Uploads the quads that reach a region, and keeps the Glyph Runs that do.</summary>
    /// <param name="slot">The slot.</param>
    /// <param name="packet">The frame.</param>
    /// <param name="regions">The regions to redraw.</param>
    /// <param name="everything">Whether the regions are the whole target, so nothing is left out.</param>
    /// <returns>The number of quads uploaded and of Glyph Runs kept in <see cref="_runs"/>.</returns>
    private (int Quads, int Runs) Upload(int slot, in FramePacket packet, ReadOnlySpan<PixelRect> regions, bool everything)
    {
        var quads = packet.Quads.Span;
        var runs = packet.GlyphRuns.Span;
        _quads.Reserve(slot, quads.Length);
        if (everything)
        {
            _quads.Upload(slot, quads);
            runs.CopyTo(_runs);

            return (quads.Length, runs.Length);
        }

        var next = 0;
        var kept = 0;
        var keptRuns = 0;
        foreach (var run in runs)
        {
            for (; next < run.QuadIndex; next++)
                kept = UploadIfReached(slot, kept, quads[next], regions);

            if (Reaches(run.Bounds, regions))
                _runs[keptRuns++] = run with { QuadIndex = kept };
        }

        for (; next < quads.Length; next++)
            kept = UploadIfReached(slot, kept, quads[next], regions);

        return (kept, keptRuns);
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

    /// <summary>Records the draw calls of the uploaded draw list, within a scissor.</summary>
    /// <param name="list">The command list, open for recording.</param>
    /// <param name="target">The render target view.</param>
    /// <param name="srgbTarget">The <c>_SRGB</c> view of the same render target.</param>
    /// <param name="size">The size of the render target, in physical pixels.</param>
    /// <param name="scissor">The pixels that may be drawn.</param>
    /// <param name="slot">The slot.</param>
    /// <param name="quadCount">The number of quads uploaded.</param>
    /// <param name="runs">The Glyph Runs prepared.</param>
    private void DrawInOrder(ID3D12GraphicsCommandList* list, D3D12_CPU_DESCRIPTOR_HANDLE target, D3D12_CPU_DESCRIPTOR_HANDLE srgbTarget,
        PixelSize size, RECT scissor, int slot, int quadCount, ReadOnlySpan<GlyphRun> runs)
    {
        var drawn = 0;
        var run = 0;
        while (run < runs.Length)
        {
            var before = runs[run].QuadIndex;
            if (before > drawn)
            {
                _quads.Draw(list, target, size, scissor, slot, drawn, before - drawn);
                drawn = before;
            }

            // Runs with no quad between them are contiguous in the glyph buffer, so they draw as one call.
            var end = run + 1;
            while (end < runs.Length && runs[end].QuadIndex == before)
                end++;

            _glyphs.Draw(list, srgbTarget, size, scissor, slot, run, end - run);
            run = end;
        }

        if (drawn < quadCount)
            _quads.Draw(list, target, size, scissor, slot, drawn, quadCount - drawn);
    }
}
