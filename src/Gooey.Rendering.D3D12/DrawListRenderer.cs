using TerraFX.Interop.DirectX;

namespace Gooey.Rendering.D3D12;

/// <summary>Draws a frame's draw list back to front: its quads and its Glyph Runs, each run among the quads where its Element is.</summary>
/// <remarks>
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

    /// <summary>Records the draw list of a frame into a command list, over what the render target already holds.</summary>
    /// <param name="list">The command list, open for recording.</param>
    /// <param name="target">The render target view, in the render target state.</param>
    /// <param name="srgbTarget">The <c>_SRGB</c> view of the same render target.</param>
    /// <param name="size">The size of the render target, in physical pixels.</param>
    /// <param name="slot">The slot whose upload buffers the GPU has finished reading.</param>
    /// <param name="packet">The frame.</param>
    /// <exception cref="InvalidOperationException">The Glyph Atlas has no room left for a new glyph.</exception>
    public void Draw(ID3D12GraphicsCommandList* list, D3D12_CPU_DESCRIPTOR_HANDLE target, D3D12_CPU_DESCRIPTOR_HANDLE srgbTarget,
        PixelSize size, int slot, in FramePacket packet)
    {
        var quads = packet.Quads.Span;
        var runs = packet.GlyphRuns.Span;
        _quads.Upload(slot, quads);
        _glyphs.Prepare(list, slot, packet);

        var drawn = 0;
        var run = 0;
        while (run < runs.Length)
        {
            var before = runs[run].QuadIndex;
            if (before > drawn)
            {
                _quads.Draw(list, target, size, slot, drawn, before - drawn);
                drawn = before;
            }

            // Runs with no quad between them are contiguous in the glyph buffer, so they draw as one call.
            var end = run + 1;
            while (end < runs.Length && runs[end].QuadIndex == before)
                end++;

            _glyphs.Draw(list, srgbTarget, size, slot, run, end - run);
            run = end;
        }

        if (drawn < quads.Length)
            _quads.Draw(list, target, size, slot, drawn, quads.Length - drawn);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _glyphs.Dispose();
        _quads.Dispose();
    }
}
