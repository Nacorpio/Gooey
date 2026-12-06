using TerraFX.Interop.DirectX;

namespace Gooey.Rendering.D3D12;

/// <summary>Holds the clips of the frame of each slot where the pixel shaders read them, one persistently mapped upload buffer per slot.</summary>
/// <param name="device">The device that creates and owns the buffers.</param>
/// <param name="slotCount">The number of frames that may be in flight at once.</param>
internal sealed unsafe class ClipBuffer(ID3D12Device* device, int slotCount) : IDisposable
{
    /// <summary>The number of clips a buffer holds before it first grows.</summary>
    private const int InitialCapacity = 16;

    /// <summary>The upload buffer of each slot.</summary>
    private readonly ID3D12Resource*[] _buffers = new ID3D12Resource*[slotCount];

    /// <summary>The mapped memory of each slot's buffer.</summary>
    private readonly ClipRegion*[] _mapped = new ClipRegion*[slotCount];

    /// <summary>The number of clips each slot's buffer holds.</summary>
    private readonly int[] _capacities = new int[slotCount];

    /// <summary>Copies the clips of a frame into a slot, with one that means none when the frame has no clips.</summary>
    /// <param name="slot">The slot whose buffer the GPU has finished reading.</param>
    /// <param name="clips">The clips, the first of which means none.</param>
    /// <returns>The GPU address of the clips.</returns>
    /// <exception cref="InvalidOperationException">A clip is not as large as the shaders expect.</exception>
    public ulong Upload(int slot, ReadOnlySpan<ClipRegion> clips)
    {
        // The shaders read a clip at fixed offsets, so a change to ClipRegion, Rect must fail loudly here.
        if (sizeof(ClipRegion) != ClipShader.Stride)
            throw new InvalidOperationException($"A clip is {sizeof(ClipRegion)} bytes, but the clip shader expects {ClipShader.Stride}.");

        var count = Math.Max(clips.Length, 1);
        if (_buffers[slot] == null || count > _capacities[slot])
        {
            if (_buffers[slot] != null)
                _buffers[slot]->Release();

            var capacity = Math.Max(count, Math.Max(InitialCapacity, _capacities[slot] * 2));
            _buffers[slot] = UploadBuffer.Create(device, (long)capacity * sizeof(ClipRegion), out var mapped);
            _mapped[slot] = (ClipRegion*)mapped;
            _capacities[slot] = capacity;
        }

        if (clips.IsEmpty)
            _mapped[slot][0] = ClipRegion.Unclipped;
        else
            clips.CopyTo(new Span<ClipRegion>(_mapped[slot], _capacities[slot]));

        return _buffers[slot]->GetGPUVirtualAddress();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var buffer in _buffers)
        {
            if (buffer != null)
                buffer->Release();
        }
    }
}
