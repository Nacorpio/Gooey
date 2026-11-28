using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;
using static TerraFX.Interop.DirectX.D3D_FEATURE_LEVEL;
using static TerraFX.Interop.DirectX.D3D12_COMMAND_LIST_TYPE;
using static TerraFX.Interop.DirectX.D3D12_FENCE_FLAGS;
using static TerraFX.Interop.DirectX.DirectX;
using static TerraFX.Interop.DirectX.DXGI_ALPHA_MODE;
using static TerraFX.Interop.DirectX.DXGI_FEATURE;
using static TerraFX.Interop.DirectX.DXGI_FORMAT;
using static TerraFX.Interop.DirectX.DXGI_SCALING;
using static TerraFX.Interop.DirectX.DXGI_SWAP_CHAIN_FLAG;
using static TerraFX.Interop.DirectX.DXGI_SWAP_EFFECT;
using static TerraFX.Interop.Windows.Windows;

namespace ChatListSpike;

/// <summary>
/// PROTOTYPE. A fixed-size Win32 window with a Direct3D 12 device and a flip-model swap chain.
/// Both variants present through this class, so presentation and frame pacing are identical.
/// </summary>
public sealed unsafe class GpuWindow : IDisposable
{
    public const int BufferCount = 3;
    public const DXGI_FORMAT Format = DXGI_FORMAT_R8G8B8A8_UNORM;

    private readonly IDXGIFactory4* _factory;
    private readonly IDXGISwapChain3* _swapChain;
    private readonly ID3D12Resource*[] _buffers = new ID3D12Resource*[BufferCount];
    private readonly ulong[] _fenceValues = new ulong[BufferCount];
    private readonly ID3D12Fence* _fence;
    private readonly HANDLE _event;
    private readonly bool _tearing;
    private readonly bool _paced;
    private readonly HANDLE _latencyHandle;
    private readonly IDXGIOutput* _output;
    private readonly ID3D12QueryHeap* _queryHeap;
    private readonly ID3D12Resource* _timestampReadback;
    private readonly ulong* _timestamps;
    private readonly bool[] _timestampsWritten = new bool[BufferCount];
    private readonly double _timestampTicksPerMs;
    private ulong _nextFenceValue = 1;
    private bool _closed;

    /// <summary>
    /// Creates and shows the window, the device and the swap chain. When <paramref name="paced"/> is
    /// <see langword="true"/>, frames are paced to the display: a waitable swap chain with a maximum frame
    /// latency of 1, plus a wait for vertical blank, so the cap holds even when the driver overrides vsync.
    /// </summary>
    public GpuWindow(string title, int width, int height, int x = 40, int y = 20, bool paced = false)
    {
        _paced = paced;
        Width = width;
        Height = height;
        Hwnd = CreateNativeWindow(title, width, height, x, y);

        IDXGIFactory4* factory;
        Check(CreateDXGIFactory2(0, __uuidof<IDXGIFactory4>(), (void**)&factory));
        _factory = factory;

        IDXGIAdapter1* adapter = null;
        ID3D12Device* device = null;
        for (uint i = 0; factory->EnumAdapters1(i, &adapter).SUCCEEDED; i++)
        {
            DXGI_ADAPTER_DESC1 desc;
            adapter->GetDesc1(&desc);
            if ((desc.Flags & (uint)DXGI_ADAPTER_FLAG.DXGI_ADAPTER_FLAG_SOFTWARE) == 0
                && D3D12CreateDevice((IUnknown*)adapter, D3D_FEATURE_LEVEL_11_0, __uuidof<ID3D12Device>(), (void**)&device).SUCCEEDED)
            {
                AdapterName = new string((char*)&desc.Description);
                break;
            }

            adapter->Release();
            adapter = null;
        }

        if (device == null)
            throw new InvalidOperationException("No Direct3D 12 hardware adapter.");

        Adapter = adapter;
        Device = device;

        var queueDesc = new D3D12_COMMAND_QUEUE_DESC { Type = D3D12_COMMAND_LIST_TYPE_DIRECT };
        ID3D12CommandQueue* queue;
        Check(device->CreateCommandQueue(&queueDesc, __uuidof<ID3D12CommandQueue>(), (void**)&queue));
        Queue = queue;

        IDXGIFactory5* factory5;
        if (factory->QueryInterface(__uuidof<IDXGIFactory5>(), (void**)&factory5).SUCCEEDED)
        {
            BOOL allow = false;
            _tearing = factory5->CheckFeatureSupport(DXGI_FEATURE_PRESENT_ALLOW_TEARING, &allow, (uint)sizeof(BOOL)).SUCCEEDED && allow;
            factory5->Release();
        }

        var swapDesc = new DXGI_SWAP_CHAIN_DESC1
        {
            Width = (uint)width,
            Height = (uint)height,
            Format = Format,
            SampleDesc = new DXGI_SAMPLE_DESC(1, 0),
            BufferUsage = DXGI.DXGI_USAGE_RENDER_TARGET_OUTPUT,
            BufferCount = BufferCount,
            Scaling = DXGI_SCALING_NONE,
            SwapEffect = DXGI_SWAP_EFFECT_FLIP_DISCARD,
            AlphaMode = DXGI_ALPHA_MODE_IGNORE,
            Flags = (_tearing ? (uint)DXGI_SWAP_CHAIN_FLAG_ALLOW_TEARING : 0)
                | (paced ? (uint)DXGI_SWAP_CHAIN_FLAG_FRAME_LATENCY_WAITABLE_OBJECT : 0),
        };
        IDXGISwapChain1* swapChain1;
        Check(factory->CreateSwapChainForHwnd((IUnknown*)queue, Hwnd, &swapDesc, null, null, &swapChain1));
        factory->MakeWindowAssociation(Hwnd, DXGI.DXGI_MWA_NO_ALT_ENTER);
        IDXGISwapChain3* swapChain;
        Check(swapChain1->QueryInterface(__uuidof<IDXGISwapChain3>(), (void**)&swapChain));
        swapChain1->Release();
        _swapChain = swapChain;

        for (uint i = 0; i < BufferCount; i++)
        {
            ID3D12Resource* buffer;
            Check(swapChain->GetBuffer(i, __uuidof<ID3D12Resource>(), (void**)&buffer));
            _buffers[i] = buffer;
        }

        ID3D12Fence* fence;
        Check(device->CreateFence(0, D3D12_FENCE_FLAG_NONE, __uuidof<ID3D12Fence>(), (void**)&fence));
        _fence = fence;
        _event = CreateEventW(null, false, false, null);

        if (paced)
        {
            IDXGISwapChain2* swapChain2;
            Check(swapChain->QueryInterface(__uuidof<IDXGISwapChain2>(), (void**)&swapChain2));
            Check(swapChain2->SetMaximumFrameLatency(1));
            _latencyHandle = swapChain2->GetFrameLatencyWaitableObject();
            swapChain2->Release();

            IDXGIOutput* output;
            Check(swapChain->GetContainingOutput(&output));
            _output = output;

            // Measures the refresh interval of the monitor the window is on, because the driver may
            // report a different mode than the one that is actually scanned out.
            output->WaitForVBlank();
            var start = System.Diagnostics.Stopwatch.GetTimestamp();
            for (var i = 0; i < 60; i++)
                output->WaitForVBlank();
            RefreshIntervalMs = (System.Diagnostics.Stopwatch.GetTimestamp() - start) * 1000.0 / System.Diagnostics.Stopwatch.Frequency / 60;
        }

        var queryDesc = new D3D12_QUERY_HEAP_DESC { Type = D3D12_QUERY_HEAP_TYPE.D3D12_QUERY_HEAP_TYPE_TIMESTAMP, Count = BufferCount * 2 };
        ID3D12QueryHeap* queryHeap;
        Check(device->CreateQueryHeap(&queryDesc, __uuidof<ID3D12QueryHeap>(), (void**)&queryHeap));
        _queryHeap = queryHeap;
        var readbackHeap = new D3D12_HEAP_PROPERTIES { Type = D3D12_HEAP_TYPE.D3D12_HEAP_TYPE_READBACK };
        var readbackDesc = new D3D12_RESOURCE_DESC
        {
            Dimension = D3D12_RESOURCE_DIMENSION.D3D12_RESOURCE_DIMENSION_BUFFER,
            Width = BufferCount * 2 * sizeof(ulong),
            Height = 1,
            DepthOrArraySize = 1,
            MipLevels = 1,
            SampleDesc = new DXGI_SAMPLE_DESC(1, 0),
            Layout = D3D12_TEXTURE_LAYOUT.D3D12_TEXTURE_LAYOUT_ROW_MAJOR,
        };
        ID3D12Resource* readback;
        Check(device->CreateCommittedResource(&readbackHeap, D3D12_HEAP_FLAGS.D3D12_HEAP_FLAG_NONE, &readbackDesc,
            D3D12_RESOURCE_STATES.D3D12_RESOURCE_STATE_COPY_DEST, null, __uuidof<ID3D12Resource>(), (void**)&readback));
        _timestampReadback = readback;
        ulong* timestamps;
        Check(readback->Map(0, null, (void**)&timestamps));
        _timestamps = timestamps;
        ulong frequency;
        Check(queue->GetTimestampFrequency(&frequency));
        _timestampTicksPerMs = frequency / 1000.0;
    }

    /// <summary>Gets the measured refresh interval of the window's monitor, in milliseconds, or 0 when frames are not paced.</summary>
    public double RefreshIntervalMs { get; }

    /// <summary>Gets the GPU time of the last completed frame that used the current back buffer, in milliseconds, or 0 when unknown.</summary>
    public double LastGpuMs { get; private set; }

    /// <summary>Records the GPU timestamp that starts the current frame's GPU work.</summary>
    public void TimestampBegin(ID3D12GraphicsCommandList* list) =>
        list->EndQuery(_queryHeap, D3D12_QUERY_TYPE.D3D12_QUERY_TYPE_TIMESTAMP, (uint)(BackBufferIndex * 2));

    /// <summary>Records the GPU timestamp that ends the current frame's GPU work, and copies both timestamps for reading later.</summary>
    public void TimestampEnd(ID3D12GraphicsCommandList* list)
    {
        var index = BackBufferIndex;
        list->EndQuery(_queryHeap, D3D12_QUERY_TYPE.D3D12_QUERY_TYPE_TIMESTAMP, (uint)(index * 2 + 1));
        list->ResolveQueryData(_queryHeap, D3D12_QUERY_TYPE.D3D12_QUERY_TYPE_TIMESTAMP, (uint)(index * 2), 2, _timestampReadback, (ulong)(index * 2 * sizeof(ulong)));
        _timestampsWritten[index] = true;
    }

    /// <summary>Gets the window handle.</summary>
    public HWND Hwnd { get; }

    /// <summary>Gets the client width, in pixels.</summary>
    public int Width { get; }

    /// <summary>Gets the client height, in pixels.</summary>
    public int Height { get; }

    /// <summary>Gets the name of the GPU.</summary>
    public string AdapterName { get; } = "";

    /// <summary>Gets whether presents may tear, which lets frame time run below the refresh interval.</summary>
    public bool Tearing => _tearing;

    /// <summary>Gets the adapter.</summary>
    public IDXGIAdapter1* Adapter { get; }

    /// <summary>Gets the device.</summary>
    public ID3D12Device* Device { get; }

    /// <summary>Gets the direct command queue that presents.</summary>
    public ID3D12CommandQueue* Queue { get; }

    /// <summary>Gets the index of the back buffer the next frame draws into.</summary>
    public int BackBufferIndex => (int)_swapChain->GetCurrentBackBufferIndex();

    /// <summary>Gets the back buffer the next frame draws into. It is in the PRESENT state.</summary>
    public ID3D12Resource* BackBuffer => _buffers[BackBufferIndex];

    /// <summary>Gets a back buffer by index.</summary>
    public ID3D12Resource* GetBuffer(int index) => _buffers[index];

    /// <summary>Waits until the GPU has finished the last frame that used the current back buffer.</summary>
    public void BeginFrame()
    {
        if (_paced)
        {
            WaitForSingleObjectEx(_latencyHandle, 1000, true);
            _output->WaitForVBlank();
        }

        var index = BackBufferIndex;
        WaitFor(_fenceValues[index]);

        LastGpuMs = 0;
        if (_timestampsWritten[index])
        {
            var begin = _timestamps[index * 2];
            var end = _timestamps[index * 2 + 1];
            if (end > begin)
                LastGpuMs = (end - begin) / _timestampTicksPerMs;
        }
    }

    /// <summary>Presents the current back buffer: on the next vertical sync when paced, otherwise at once.</summary>
    public void Present()
    {
        var index = BackBufferIndex;
        if (_paced)
            Check(_swapChain->Present(1, 0));
        else
            Check(_swapChain->Present(0, _tearing ? DXGI.DXGI_PRESENT_ALLOW_TEARING : 0));
        _fenceValues[index] = _nextFenceValue;
        Check(Queue->Signal(_fence, _nextFenceValue++));
    }

    /// <summary>Waits until the GPU has finished all submitted work.</summary>
    public void WaitIdle()
    {
        Check(Queue->Signal(_fence, _nextFenceValue));
        WaitFor(_nextFenceValue++);
    }

    /// <summary>Waits for submitted work, copies the current back buffer and writes it as a 32-bit BMP. For checking output only.</summary>
    public void CaptureBackBuffer(string path)
    {
        var rowPitch = (uint)((Width * 4 + 255) & ~255);
        var heap = new D3D12_HEAP_PROPERTIES { Type = D3D12_HEAP_TYPE.D3D12_HEAP_TYPE_READBACK };
        var desc = new D3D12_RESOURCE_DESC
        {
            Dimension = D3D12_RESOURCE_DIMENSION.D3D12_RESOURCE_DIMENSION_BUFFER,
            Width = rowPitch * (ulong)Height,
            Height = 1,
            DepthOrArraySize = 1,
            MipLevels = 1,
            SampleDesc = new DXGI_SAMPLE_DESC(1, 0),
            Layout = D3D12_TEXTURE_LAYOUT.D3D12_TEXTURE_LAYOUT_ROW_MAJOR,
        };
        ID3D12Resource* readback;
        Check(Device->CreateCommittedResource(&heap, D3D12_HEAP_FLAGS.D3D12_HEAP_FLAG_NONE, &desc,
            D3D12_RESOURCE_STATES.D3D12_RESOURCE_STATE_COPY_DEST, null, __uuidof<ID3D12Resource>(), (void**)&readback));
        ID3D12CommandAllocator* allocator;
        Check(Device->CreateCommandAllocator(D3D12_COMMAND_LIST_TYPE_DIRECT, __uuidof<ID3D12CommandAllocator>(), (void**)&allocator));
        ID3D12GraphicsCommandList* list;
        Check(Device->CreateCommandList(0, D3D12_COMMAND_LIST_TYPE_DIRECT, allocator, null, __uuidof<ID3D12GraphicsCommandList>(), (void**)&list));

        var buffer = BackBuffer;
        var barrier = new D3D12_RESOURCE_BARRIER { Type = D3D12_RESOURCE_BARRIER_TYPE.D3D12_RESOURCE_BARRIER_TYPE_TRANSITION };
        barrier.Anonymous.Transition.pResource = buffer;
        barrier.Anonymous.Transition.Subresource = D3D12.D3D12_RESOURCE_BARRIER_ALL_SUBRESOURCES;
        barrier.Anonymous.Transition.StateBefore = D3D12_RESOURCE_STATES.D3D12_RESOURCE_STATE_PRESENT;
        barrier.Anonymous.Transition.StateAfter = D3D12_RESOURCE_STATES.D3D12_RESOURCE_STATE_COPY_SOURCE;
        list->ResourceBarrier(1, &barrier);
        var source = new D3D12_TEXTURE_COPY_LOCATION { pResource = buffer, Type = D3D12_TEXTURE_COPY_TYPE.D3D12_TEXTURE_COPY_TYPE_SUBRESOURCE_INDEX };
        var destination = new D3D12_TEXTURE_COPY_LOCATION { pResource = readback, Type = D3D12_TEXTURE_COPY_TYPE.D3D12_TEXTURE_COPY_TYPE_PLACED_FOOTPRINT };
        destination.Anonymous.PlacedFootprint.Footprint = new D3D12_SUBRESOURCE_FOOTPRINT
        {
            Format = Format,
            Width = (uint)Width,
            Height = (uint)Height,
            Depth = 1,
            RowPitch = rowPitch,
        };
        list->CopyTextureRegion(&destination, 0, 0, 0, &source, null);
        barrier.Anonymous.Transition.StateBefore = D3D12_RESOURCE_STATES.D3D12_RESOURCE_STATE_COPY_SOURCE;
        barrier.Anonymous.Transition.StateAfter = D3D12_RESOURCE_STATES.D3D12_RESOURCE_STATE_PRESENT;
        list->ResourceBarrier(1, &barrier);
        Check(list->Close());
        var lists = (ID3D12CommandList*)list;
        Queue->ExecuteCommandLists(1, &lists);
        WaitIdle();

        byte* data;
        Check(readback->Map(0, null, (void**)&data));
        var pixels = new byte[Width * Height * 4];
        for (var y = 0; y < Height; y++)
        {
            var row = data + (Height - 1 - y) * rowPitch;
            for (var x = 0; x < Width; x++)
            {
                var i = (y * Width + x) * 4;
                pixels[i] = row[x * 4 + 2];
                pixels[i + 1] = row[x * 4 + 1];
                pixels[i + 2] = row[x * 4];
                pixels[i + 3] = 255;
            }
        }

        readback->Unmap(0, null);
        using var file = File.Create(path);
        using var writer = new BinaryWriter(file);
        writer.Write((ushort)0x4D42);
        writer.Write(54 + pixels.Length);
        writer.Write(0);
        writer.Write(54);
        writer.Write(40);
        writer.Write(Width);
        writer.Write(Height);
        writer.Write((ushort)1);
        writer.Write((ushort)32);
        writer.Write(0);
        writer.Write(pixels.Length);
        writer.Write(2835);
        writer.Write(2835);
        writer.Write(0);
        writer.Write(0);
        writer.Write(pixels);

        list->Release();
        allocator->Release();
        readback->Release();
    }

    /// <summary>Handles pending window messages; returns <see langword="false"/> once the window has closed.</summary>
    public bool PumpMessages()
    {
        MSG message;
        while (PeekMessageW(&message, HWND.NULL, 0, 0, PM.PM_REMOVE))
        {
            if (message.message == WM.WM_QUIT)
                _closed = true;
            TranslateMessage(&message);
            DispatchMessageW(&message);
        }

        return !_closed;
    }

    /// <summary>Throws when <paramref name="result"/> is a failure.</summary>
    public static void Check(HRESULT result, [CallerArgumentExpression(nameof(result))] string call = "")
    {
        if (result.FAILED)
            throw new COMException(call, result.Value);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        WaitIdle();
        foreach (var buffer in _buffers)
            buffer->Release();
        _swapChain->Release();
        _fence->Release();
        _timestampReadback->Release();
        _queryHeap->Release();
        if (_output != null)
            _output->Release();
        Queue->Release();
        Device->Release();
        Adapter->Release();
        _factory->Release();
        CloseHandle(_event);
        DestroyWindow(Hwnd);
    }

    private void WaitFor(ulong value)
    {
        if (_fence->GetCompletedValue() >= value)
            return;

        Check(_fence->SetEventOnCompletion(value, _event));
        WaitForSingleObject(_event, INFINITE);
    }

    private static HWND CreateNativeWindow(string title, int width, int height, int x, int y)
    {
        var instance = GetModuleHandleW(null);
        fixed (char* className = "GooeyChatListSpike")
        fixed (char* windowTitle = title)
        {
            var windowClass = new WNDCLASSEXW
            {
                cbSize = (uint)sizeof(WNDCLASSEXW),
                style = CS.CS_HREDRAW | CS.CS_VREDRAW,
                lpfnWndProc = &WindowProc,
                hInstance = instance,
                hCursor = LoadCursorW(HINSTANCE.NULL, IDC.IDC_ARROW),
                lpszClassName = className,
            };
            RegisterClassExW(&windowClass);

            var style = WS.WS_OVERLAPPED | WS.WS_CAPTION | WS.WS_SYSMENU | WS.WS_MINIMIZEBOX;
            var rect = new RECT(0, 0, width, height);
            AdjustWindowRect(&rect, (uint)style, false);
            var hwnd = CreateWindowExW(0, className, windowTitle, (uint)style | WS.WS_VISIBLE, x, y,
                rect.right - rect.left, rect.bottom - rect.top, HWND.NULL, HMENU.NULL, instance, null);
            if (hwnd == HWND.NULL)
                throw new InvalidOperationException("CreateWindowExW failed.");

            return hwnd;
        }
    }

    [UnmanagedCallersOnly]
    private static LRESULT WindowProc(HWND hwnd, uint message, WPARAM wParam, LPARAM lParam)
    {
        if (message == WM.WM_DESTROY)
        {
            PostQuitMessage(0);
            return 0;
        }

        return DefWindowProcW(hwnd, message, wParam, lParam);
    }
}
