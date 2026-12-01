using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;
using static TerraFX.Interop.DirectX.D3D_FEATURE_LEVEL;
using static TerraFX.Interop.DirectX.D3D12_COMMAND_LIST_TYPE;
using static TerraFX.Interop.DirectX.DirectX;
using static TerraFX.Interop.DirectX.DXGI_ADAPTER_FLAG;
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
    /// <summary>
    /// Lets one surface on WARP at a time run a frame on the GPU. WARP crashed the process when surfaces on other
    /// threads ran their first draw calls at the same time.
    /// </summary>
    internal static readonly Lock WarpSubmission = new();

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
            device = CreateDevice(factory, useWarp, out var isWarp);

            var queueDesc = new D3D12_COMMAND_QUEUE_DESC { Type = D3D12_COMMAND_LIST_TYPE_DIRECT };
            ID3D12CommandQueue* queue;
            Direct3D12Surface.ThrowIfFailed(device->CreateCommandQueue(&queueDesc, __uuidof<ID3D12CommandQueue>(), (void**)&queue));

            Factory = factory;
            Device = device;
            Queue = queue;
            IsWarp = isWarp;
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

    /// <summary>Gets whether the device runs on the WARP software adapter, whose frames must run one at a time in the process.</summary>
    public bool IsWarp { get; }

    /// <summary>Creates a device on the first hardware adapter that supports Direct3D 12, or on WARP when there is none or when asked to.</summary>
    /// <param name="factory">The DXGI factory that lists the adapters.</param>
    /// <param name="useWarp">Whether to use the WARP software adapter even when a hardware adapter exists.</param>
    /// <param name="isWarp">Whether the device runs on the WARP software adapter.</param>
    /// <returns>The new device.</returns>
    private static ID3D12Device* CreateDevice(IDXGIFactory4* factory, bool useWarp, out bool isWarp)
    {
        isWarp = false;
        ID3D12Device* device = null;
        IDXGIAdapter1* adapter;
        for (uint i = 0; !useWarp && factory->EnumAdapters1(i, &adapter).SUCCEEDED; i++)
        {
            DXGI_ADAPTER_DESC1 desc;
            adapter->GetDesc1(&desc);
            var isSoftware = (desc.Flags & (uint)DXGI_ADAPTER_FLAG_SOFTWARE) != 0;
            var created = !isSoftware
                && D3D12CreateDevice((IUnknown*)adapter, D3D_FEATURE_LEVEL_11_0, __uuidof<ID3D12Device>(), (void**)&device).SUCCEEDED;
            adapter->Release();

            if (created)
                return device;
        }

        isWarp = true;
        IDXGIAdapter* warp;
        Direct3D12Surface.ThrowIfFailed(factory->EnumWarpAdapter(__uuidof<IDXGIAdapter>(), (void**)&warp));
        try
        {
            Direct3D12Surface.ThrowIfFailed(D3D12CreateDevice((IUnknown*)warp, D3D_FEATURE_LEVEL_11_0, __uuidof<ID3D12Device>(), (void**)&device));
        }
        finally
        {
            warp->Release();
        }

        return device;
    }
}
