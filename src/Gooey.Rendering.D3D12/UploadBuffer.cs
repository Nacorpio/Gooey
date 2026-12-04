using TerraFX.Interop.DirectX;
using static TerraFX.Interop.DirectX.D3D12_HEAP_FLAGS;
using static TerraFX.Interop.DirectX.D3D12_HEAP_TYPE;
using static TerraFX.Interop.DirectX.D3D12_RESOURCE_DIMENSION;
using static TerraFX.Interop.DirectX.D3D12_RESOURCE_STATES;
using static TerraFX.Interop.DirectX.D3D12_TEXTURE_LAYOUT;
using static TerraFX.Interop.Windows.Windows;

namespace Gooey.Rendering.D3D12;

/// <summary>Creates buffers the CPU writes and the GPU reads.</summary>
internal static unsafe class UploadBuffer
{
    /// <summary>Creates an upload buffer and maps it for the whole of its life.</summary>
    /// <param name="device">The device that creates the buffer.</param>
    /// <param name="bytes">The size of the buffer, in bytes.</param>
    /// <param name="mapped">The mapped memory.</param>
    /// <returns>The buffer, which the caller releases.</returns>
    /// <exception cref="System.Runtime.InteropServices.COMException">Direct3D 12 failed.</exception>
    public static ID3D12Resource* Create(ID3D12Device* device, long bytes, out void* mapped)
    {
        var desc = new D3D12_RESOURCE_DESC
        {
            Dimension = D3D12_RESOURCE_DIMENSION_BUFFER,
            Width = (ulong)bytes,
            Height = 1,
            DepthOrArraySize = 1,
            MipLevels = 1,
            SampleDesc = new DXGI_SAMPLE_DESC(1, 0),
            Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR,
        };
        var heap = new D3D12_HEAP_PROPERTIES { Type = D3D12_HEAP_TYPE_UPLOAD };
        ID3D12Resource* buffer;
        Direct3D12Surface.ThrowIfFailed(device->CreateCommittedResource(&heap, D3D12_HEAP_FLAG_NONE, &desc,
            D3D12_RESOURCE_STATE_GENERIC_READ, null, __uuidof<ID3D12Resource>(), (void**)&buffer));

        void* pointer;
        var nothingRead = new D3D12_RANGE();
        Direct3D12Surface.ThrowIfFailed(buffer->Map(0, &nothingRead, &pointer));
        mapped = pointer;

        return buffer;
    }
}
