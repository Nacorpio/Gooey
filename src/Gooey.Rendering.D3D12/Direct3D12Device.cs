using TerraFX.Interop.DirectX;
using static TerraFX.Interop.DirectX.D3D12_COMMAND_LIST_TYPE;
using static TerraFX.Interop.DirectX.DirectX;
using static TerraFX.Interop.Windows.Windows;

namespace Gooey.Rendering.D3D12;

/// <summary>A DXGI factory, a Direct3D 12 device and its direct queue, which a surface takes over when it is created.</summary>
/// <remarks>
/// <para>
/// Creating the device loads the GPU driver, which is most of the time a window takes to open, so
/// <see cref="Direct3D12Backend.Prepare"/> creates one on another thread while the window is created. The objects are
/// free-threaded; the surface that takes them over uses and releases them on its render thread.
/// </para>
/// </remarks>
internal sealed unsafe class Direct3D12Device
{
    /// <summary>Creates the factory, the device and the queue.</summary>
    /// <param name="useWarp">Whether to use the WARP software adapter even when a hardware adapter exists.</param>
    /// <exception cref="System.Runtime.InteropServices.COMException">Direct3D 12 or DXGI failed.</exception>
    public Direct3D12Device(bool useWarp)
    {
        IDXGIFactory4* factory;
        Direct3D12Surface.ThrowIfFailed(CreateDXGIFactory2(0, __uuidof<IDXGIFactory4>(), (void**)&factory));
        ID3D12Device* device = null;
        try
        {
            device = Direct3D12Surface.CreateDevice(factory, useWarp);

            var queueDesc = new D3D12_COMMAND_QUEUE_DESC { Type = D3D12_COMMAND_LIST_TYPE_DIRECT };
            ID3D12CommandQueue* queue;
            Direct3D12Surface.ThrowIfFailed(device->CreateCommandQueue(&queueDesc, __uuidof<ID3D12CommandQueue>(), (void**)&queue));

            Factory = factory;
            Device = device;
            Queue = queue;
        }
        catch
        {
            if (device != null)
                device->Release();

            factory->Release();

            throw;
        }
    }

    /// <summary>Gets the factory that created the device, which the owner releases once it has made its swap chain.</summary>
    public IDXGIFactory4* Factory { get; }

    /// <summary>Gets the device, which the owner releases.</summary>
    public ID3D12Device* Device { get; }

    /// <summary>Gets the direct queue, which the owner releases.</summary>
    public ID3D12CommandQueue* Queue { get; }
}
