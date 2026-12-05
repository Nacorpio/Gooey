using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;
using static TerraFX.Interop.DirectX.D3D12_COMMAND_LIST_TYPE;
using static TerraFX.Interop.DirectX.D3D12_DESCRIPTOR_HEAP_TYPE;
using static TerraFX.Interop.DirectX.D3D12_FENCE_FLAGS;
using static TerraFX.Interop.DirectX.D3D12_RESOURCE_STATES;
using static TerraFX.Interop.DirectX.DirectX;
using static TerraFX.Interop.DirectX.DXGI_ALPHA_MODE;
using static TerraFX.Interop.DirectX.DXGI_FORMAT;
using static TerraFX.Interop.DirectX.DXGI_SCALING;
using static TerraFX.Interop.DirectX.DXGI_SWAP_CHAIN_FLAG;
using static TerraFX.Interop.DirectX.DXGI_SWAP_EFFECT;
using static TerraFX.Interop.Windows.Windows;

namespace Gooey.Rendering.D3D12;

/// <summary>A Direct3D 12 device, queue and waitable flip-model swap chain that present into one Win32 window.</summary>
/// <remarks>
/// <para>
/// The swap chain is flip sequential, so each buffer keeps its last frame: a frame redraws only the regions its buffer
/// lacks, which a <see cref="DamageHistory"/> keeps, and presents the packet's Damage as dirty rectangles. New and
/// resized buffers are redrawn whole.
/// </para>
/// </remarks>
internal sealed unsafe class Direct3D12Surface : IGpuSurface
{
    /// <summary>The number of swap chain buffers.</summary>
    private const int BufferCount = 2;

    /// <summary>The swap chain format, gamma-encoded sRGB values written as they are.</summary>
    private const DXGI_FORMAT Format = DXGI_FORMAT_B8G8R8A8_UNORM;

    /// <summary>The format of the second view of each buffer, which blends glyphs in linear light.</summary>
    private const DXGI_FORMAT SrgbFormat = DXGI_FORMAT_B8G8R8A8_UNORM_SRGB;

    /// <summary>The swap chain flags, which <c>ResizeBuffers</c> must repeat.</summary>
    private const uint SwapChainFlags = (uint)DXGI_SWAP_CHAIN_FLAG_FRAME_LATENCY_WAITABLE_OBJECT;

    /// <summary>The swap chain buffers.</summary>
    private readonly ID3D12Resource*[] _buffers = new ID3D12Resource*[BufferCount];

    /// <summary>The command allocator of each buffer.</summary>
    private readonly ID3D12CommandAllocator*[] _allocators = new ID3D12CommandAllocator*[BufferCount];

    /// <summary>The fence value that marks the end of the last frame that used each buffer.</summary>
    private readonly ulong[] _fenceValues = new ulong[BufferCount];

    /// <summary>The device.</summary>
    private readonly ID3D12Device* _device;

    /// <summary>The direct queue that executes and presents.</summary>
    private readonly ID3D12CommandQueue* _queue;

    /// <summary>The swap chain.</summary>
    private readonly IDXGISwapChain3* _swapChain;

    /// <summary>The heap that holds two render target views per buffer: a plain one, then after all of those an sRGB one.</summary>
    private readonly ID3D12DescriptorHeap* _rtvHeap;

    /// <summary>The size of one render target view in <see cref="_rtvHeap"/>.</summary>
    private readonly uint _rtvSize;

    /// <summary>The command list every frame is recorded into.</summary>
    private readonly ID3D12GraphicsCommandList* _commandList;

    /// <summary>The fence the queue signals after each frame.</summary>
    private readonly ID3D12Fence* _fence;

    /// <summary>The event that waits for <see cref="_fence"/>.</summary>
    private readonly HANDLE _fenceEvent;

    /// <summary>The swap chain's waitable object, signaled when it can take another frame.</summary>
    private readonly HANDLE _frameLatencyWaitable;

    /// <summary>Draws each frame's draw list, with one slot per swap chain buffer.</summary>
    private readonly DrawListRenderer _drawList;

    /// <summary>Whether each frame waits for the GPU while holding <see cref="Direct3D12Device.WarpSubmission"/>, which WARP needs.</summary>
    private readonly bool _serializesFrames;

    /// <summary>What each buffer must redraw to show the latest frame.</summary>
    private readonly DamageHistory _damage = new(BufferCount);

    /// <summary>The dirty rectangles of the frame being presented, reused from frame to frame.</summary>
    private RECT[] _dirtyRects = new RECT[MergingDamageStrategy.Default.MaxRegions];

    /// <summary>The number of rectangles in <see cref="_dirtyRects"/>, or <c>0</c> to present the whole buffer.</summary>
    private int _dirtyRectCount;

    /// <summary>Whether a frame was presented since the buffers were created, which presenting dirty rectangles requires.</summary>
    private bool _hasPresented;

    /// <summary>The next value to signal on <see cref="_fence"/>.</summary>
    private ulong _nextFenceValue = 1;

    /// <summary>The size of the swap chain buffers.</summary>
    private PixelSize _size;

    /// <summary>Creates a swap chain of the given size for a window, taking over a device and its queue.</summary>
    /// <param name="gpu">The factory, device and queue, which the surface releases.</param>
    /// <param name="hwnd">The window to present into.</param>
    /// <param name="size">The initial size of the swap chain, in physical pixels.</param>
    /// <param name="eviction">Picks the glyphs that leave the Glyph Atlas when it is full.</param>
    /// <exception cref="COMException">Direct3D 12 or DXGI failed.</exception>
    public Direct3D12Surface(Direct3D12Device gpu, nint hwnd, PixelSize size, IGlyphEvictionStrategy eviction)
    {
        _size = size;
        _device = gpu.Device;
        _queue = gpu.Queue;
        _serializesFrames = gpu.IsWarp;

        var factory = gpu.Factory;
        try
        {
            var swapChainDesc = new DXGI_SWAP_CHAIN_DESC1
            {
                Width = (uint)size.Width,
                Height = (uint)size.Height,
                Format = Format,
                SampleDesc = new DXGI_SAMPLE_DESC(1, 0),
                BufferUsage = DXGI.DXGI_USAGE_RENDER_TARGET_OUTPUT,
                BufferCount = BufferCount,
                Scaling = DXGI_SCALING_NONE,
                SwapEffect = DXGI_SWAP_EFFECT_FLIP_SEQUENTIAL,
                AlphaMode = DXGI_ALPHA_MODE_IGNORE,
                Flags = SwapChainFlags,
            };
            IDXGISwapChain1* swapChain1;
            ThrowIfFailed(factory->CreateSwapChainForHwnd((IUnknown*)_queue, (HWND)hwnd, &swapChainDesc, null, null, &swapChain1));
            ThrowIfFailed(factory->MakeWindowAssociation((HWND)hwnd, DXGI.DXGI_MWA_NO_ALT_ENTER));
            IDXGISwapChain3* swapChain;
            ThrowIfFailed(swapChain1->QueryInterface(__uuidof<IDXGISwapChain3>(), (void**)&swapChain));
            swapChain1->Release();
            _swapChain = swapChain;

            ThrowIfFailed(swapChain->SetMaximumFrameLatency(1));
            _frameLatencyWaitable = swapChain->GetFrameLatencyWaitableObject();
        }
        finally
        {
            factory->Release();
        }

        var heapDesc = new D3D12_DESCRIPTOR_HEAP_DESC { Type = D3D12_DESCRIPTOR_HEAP_TYPE_RTV, NumDescriptors = BufferCount * 2 };
        ID3D12DescriptorHeap* rtvHeap;
        ThrowIfFailed(_device->CreateDescriptorHeap(&heapDesc, __uuidof<ID3D12DescriptorHeap>(), (void**)&rtvHeap));
        _rtvHeap = rtvHeap;
        _rtvSize = _device->GetDescriptorHandleIncrementSize(D3D12_DESCRIPTOR_HEAP_TYPE_RTV);

        for (var i = 0; i < BufferCount; i++)
        {
            ID3D12CommandAllocator* allocator;
            ThrowIfFailed(_device->CreateCommandAllocator(D3D12_COMMAND_LIST_TYPE_DIRECT, __uuidof<ID3D12CommandAllocator>(), (void**)&allocator));
            _allocators[i] = allocator;
        }

        ID3D12GraphicsCommandList* commandList;
        ThrowIfFailed(_device->CreateCommandList(0, D3D12_COMMAND_LIST_TYPE_DIRECT, _allocators[0], null,
            __uuidof<ID3D12GraphicsCommandList>(), (void**)&commandList));
        ThrowIfFailed(commandList->Close());
        _commandList = commandList;

        ID3D12Fence* fence;
        ThrowIfFailed(_device->CreateFence(0, D3D12_FENCE_FLAG_NONE, __uuidof<ID3D12Fence>(), (void**)&fence));
        _fence = fence;
        _fenceEvent = CreateEventW(null, false, false, null);
        _drawList = new DrawListRenderer(_device, Format, SrgbFormat, BufferCount, eviction);

        AcquireBuffers();
    }

    /// <inheritdoc/>
    public void WaitUntilReady() => WaitForSingleObjectEx(_frameLatencyWaitable, 1000, true);

    /// <inheritdoc/>
    public void Render(in FramePacket packet)
    {
        if (packet.Size != _size && !packet.Size.IsEmpty)
            ResizeBuffers(packet.Size);

        var index = _swapChain->GetCurrentBackBufferIndex();
        WaitForFence(_fenceValues[index]);

        var allocator = _allocators[index];
        ThrowIfFailed(allocator->Reset());
        ThrowIfFailed(_commandList->Reset(allocator, null));

        var buffer = _buffers[index];
        Transition(buffer, D3D12_RESOURCE_STATE_PRESENT, D3D12_RESOURCE_STATE_RENDER_TARGET);

        // A texture the frame before may still read is released only once the GPU has finished it.
        if (_drawList.BeginFrame((int)index, packet))
        {
            WaitForFence(_nextFenceValue - 1);
            _drawList.ReleaseRetired();
        }

        var rtv = RenderTargetView(index);
        _damage.Add(packet.Damage.Span);
        _drawList.Draw(_commandList, rtv, RenderTargetView(BufferCount + index), _size, (int)index, packet, _damage.Pending((int)index));
        _damage.MarkDrawn((int)index);
        KeepDirtyRects(packet.Damage.Span);

        Transition(buffer, D3D12_RESOURCE_STATE_RENDER_TARGET, D3D12_RESOURCE_STATE_PRESENT);
        ThrowIfFailed(_commandList->Close());

        if (!_serializesFrames)
        {
            Submit(index);
        }
        else
        {
            lock (Direct3D12Device.WarpSubmission)
            {
                Submit(index);
                WaitForFence(_fenceValues[index]);
            }
        }

        if (_drawList.HasStagingToRelease((int)index))
        {
            WaitForFence(_fenceValues[index]);
            _drawList.ReleaseStaging((int)index);
        }
    }

    /// <inheritdoc/>
    public PictureStatistics Pictures => _drawList.Pictures;

    /// <inheritdoc/>
    public GlyphStatistics Glyphs => _drawList.Glyphs;

    /// <summary>Executes the recorded command list, presents, and marks the end of the frame on the fence.</summary>
    /// <param name="index">The index of the swap chain buffer the frame drew into.</param>
    private void Submit(uint index)
    {
        var lists = (ID3D12CommandList*)_commandList;
        _queue->ExecuteCommandLists(1, &lists);

        fixed (RECT* rects = _dirtyRects)
        {
            var parameters = new DXGI_PRESENT_PARAMETERS { DirtyRectsCount = (uint)_dirtyRectCount, pDirtyRects = _dirtyRectCount == 0 ? null : rects };
            ThrowIfFailed(_swapChain->Present1(1, 0, &parameters));
        }

        _hasPresented = true;
        _fenceValues[index] = _nextFenceValue;
        ThrowIfFailed(_queue->Signal(_fence, _nextFenceValue++));
    }

    /// <summary>Keeps the regions that differ from the frame presented before, which the next present tells the compositor.</summary>
    /// <param name="damage">The Damage of the packet.</param>
    private void KeepDirtyRects(ReadOnlySpan<PixelRect> damage)
    {
        _dirtyRectCount = 0;
        if (!_hasPresented)
            return;

        if (_dirtyRects.Length < damage.Length)
            _dirtyRects = new RECT[damage.Length];

        var buffers = new PixelRect(0, 0, _size.Width, _size.Height);
        foreach (var region in damage)
        {
            var inside = region.Intersect(buffers);
            if (!inside.IsEmpty)
                _dirtyRects[_dirtyRectCount++] = new RECT(inside.X, inside.Y, inside.Right, inside.Bottom);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        WaitForIdle();

        ReleaseBuffers();
        _drawList.Dispose();
        foreach (var allocator in _allocators)
            allocator->Release();

        _commandList->Release();
        _rtvHeap->Release();
        _fence->Release();
        _swapChain->Release();
        _queue->Release();
        _device->Release();
        CloseHandle(_fenceEvent);
        CloseHandle(_frameLatencyWaitable);
    }

    /// <summary>Resizes the swap chain buffers once the GPU has finished with them.</summary>
    /// <param name="size">The new size, in physical pixels.</param>
    private void ResizeBuffers(PixelSize size)
    {
        WaitForIdle();
        ReleaseBuffers();

        ThrowIfFailed(_swapChain->ResizeBuffers(BufferCount, (uint)size.Width, (uint)size.Height, Format, SwapChainFlags));
        _size = size;

        AcquireBuffers();
    }

    /// <summary>Gets the swap chain buffers and creates a plain and an sRGB render target view for each.</summary>
    private void AcquireBuffers()
    {
        _damage.Reset(_size);
        _hasPresented = false;

        for (uint i = 0; i < BufferCount; i++)
        {
            ID3D12Resource* buffer;
            ThrowIfFailed(_swapChain->GetBuffer(i, __uuidof<ID3D12Resource>(), (void**)&buffer));
            _buffers[i] = buffer;
            _device->CreateRenderTargetView(buffer, null, RenderTargetView(i));
            var srgbDesc = new D3D12_RENDER_TARGET_VIEW_DESC { Format = SrgbFormat, ViewDimension = D3D12_RTV_DIMENSION.D3D12_RTV_DIMENSION_TEXTURE2D };
            _device->CreateRenderTargetView(buffer, &srgbDesc, RenderTargetView(BufferCount + i));
        }
    }

    /// <summary>Releases the swap chain buffers, which <c>ResizeBuffers</c> requires.</summary>
    private void ReleaseBuffers()
    {
        for (var i = 0; i < BufferCount; i++)
        {
            if (_buffers[i] != null)
                _buffers[i]->Release();
            _buffers[i] = null;
        }
    }

    /// <summary>Gets a render target view.</summary>
    /// <param name="index">The buffer index for a plain view, or the buffer count plus the buffer index for an sRGB view.</param>
    /// <returns>The CPU handle of the view.</returns>
    private D3D12_CPU_DESCRIPTOR_HANDLE RenderTargetView(uint index) =>
        new() { ptr = _rtvHeap->GetCPUDescriptorHandleForHeapStart().ptr + index * _rtvSize };

    /// <summary>Records a state transition of a whole resource.</summary>
    /// <param name="resource">The resource.</param>
    /// <param name="before">The state it is in.</param>
    /// <param name="after">The state it moves to.</param>
    private void Transition(ID3D12Resource* resource, D3D12_RESOURCE_STATES before, D3D12_RESOURCE_STATES after)
    {
        var barrier = D3D12_RESOURCE_BARRIER.InitTransition(resource, before, after);
        _commandList->ResourceBarrier(1, &barrier);
    }

    /// <summary>Waits until the GPU has finished all submitted work.</summary>
    private void WaitForIdle()
    {
        var value = _nextFenceValue++;
        ThrowIfFailed(_queue->Signal(_fence, value));
        WaitForFence(value);
    }

    /// <summary>Waits until the fence reaches a value.</summary>
    /// <param name="value">The value to wait for.</param>
    private void WaitForFence(ulong value)
    {
        if (_fence->GetCompletedValue() >= value)
            return;

        ThrowIfFailed(_fence->SetEventOnCompletion(value, _fenceEvent));
        WaitForSingleObject(_fenceEvent, INFINITE);
    }

    /// <summary>Throws when a Direct3D or DXGI call failed.</summary>
    /// <param name="result">The result of the call.</param>
    /// <param name="call">The call, filled in by the compiler.</param>
    /// <exception cref="COMException"><paramref name="result"/> is a failure.</exception>
    internal static void ThrowIfFailed(HRESULT result, [CallerArgumentExpression(nameof(result))] string call = "")
    {
        if (result.FAILED)
            throw new COMException(call, result.Value);
    }
}
