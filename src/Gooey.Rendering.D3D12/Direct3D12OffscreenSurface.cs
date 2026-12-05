using System.Runtime.InteropServices;
using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;
using static TerraFX.Interop.DirectX.D3D12_COMMAND_LIST_TYPE;
using static TerraFX.Interop.DirectX.D3D12_DESCRIPTOR_HEAP_TYPE;
using static TerraFX.Interop.DirectX.D3D12_FENCE_FLAGS;
using static TerraFX.Interop.DirectX.D3D12_HEAP_FLAGS;
using static TerraFX.Interop.DirectX.D3D12_HEAP_TYPE;
using static TerraFX.Interop.DirectX.D3D12_RESOURCE_DIMENSION;
using static TerraFX.Interop.DirectX.D3D12_RESOURCE_FLAGS;
using static TerraFX.Interop.DirectX.D3D12_RESOURCE_STATES;
using static TerraFX.Interop.DirectX.D3D12_TEXTURE_COPY_TYPE;
using static TerraFX.Interop.DirectX.D3D12_TEXTURE_LAYOUT;
using static TerraFX.Interop.DirectX.DirectX;
using static TerraFX.Interop.DirectX.DXGI_FORMAT;
using static TerraFX.Interop.Windows.Windows;

namespace Gooey.Rendering.D3D12;

/// <summary>A Direct3D 12 device and queue that render into a texture instead of a window, and read each frame back for tests.</summary>
/// <remarks>
/// <para>
/// Every frame is copied into a readback buffer and waited for before <see cref="Render"/> returns, so
/// <see cref="Capture"/> can copy the last frame from any thread. This trades GPU overlap for simplicity, which suits
/// tests on the WARP software adapter.
/// </para>
/// <para>
/// Like the swap chain, the surface draws into two render targets in turn and redraws only what each lacks, which a
/// <see cref="DamageHistory"/> keeps, so tests of its pixels cover how a swap chain reuses its buffers.
/// </para>
/// </remarks>
internal sealed unsafe class Direct3D12OffscreenSurface : IGpuSurface
{
    /// <summary>The number of render targets, as many as the swap chain has buffers.</summary>
    private const int TargetCount = 2;

    /// <summary>The render target format, gamma-encoded sRGB values written as they are, as on the swap chain.</summary>
    private const DXGI_FORMAT Format = DXGI_FORMAT_B8G8R8A8_UNORM;

    /// <summary>The format of the second view of the render target, which blends glyphs in linear light.</summary>
    private const DXGI_FORMAT SrgbFormat = DXGI_FORMAT_B8G8R8A8_UNORM_SRGB;

    /// <summary>The format the render target is created with, so it can have both views.</summary>
    private const DXGI_FORMAT TypelessFormat = DXGI_FORMAT_B8G8R8A8_TYPELESS;

    /// <summary>Guards the readback buffer between the render thread and <see cref="Capture"/>.</summary>
    private readonly Lock _gate = new();

    /// <summary>The device.</summary>
    private readonly ID3D12Device* _device;

    /// <summary>The direct queue that executes the frames.</summary>
    private readonly ID3D12CommandQueue* _queue;

    /// <summary>The command allocator, reset each frame once the previous frame has finished.</summary>
    private readonly ID3D12CommandAllocator* _allocator;

    /// <summary>The command list every frame is recorded into.</summary>
    private readonly ID3D12GraphicsCommandList* _commandList;

    /// <summary>The heap that holds the plain view of each render target, then the sRGB view of each.</summary>
    private readonly ID3D12DescriptorHeap* _rtvHeap;

    /// <summary>The fence the queue signals after each frame.</summary>
    private readonly ID3D12Fence* _fence;

    /// <summary>The event that waits for <see cref="_fence"/>.</summary>
    private readonly HANDLE _fenceEvent;

    /// <summary>Draws each frame's draw list; one slot suffices, since every frame is waited for.</summary>
    private readonly DrawListRenderer _drawList;

    /// <summary>The textures frames are drawn into in turn, kept in the copy source state between frames.</summary>
    private readonly ID3D12Resource*[] _targets = new ID3D12Resource*[TargetCount];

    /// <summary>What each render target must redraw to show the latest frame.</summary>
    private readonly DamageHistory _damage = new(TargetCount);

    /// <summary>The index of the render target the next frame is drawn into.</summary>
    private int _next;

    /// <summary>The CPU-readable buffer each frame is copied into.</summary>
    private ID3D12Resource* _readback;

    /// <summary>The layout of the texture's rows in <see cref="_readback"/>.</summary>
    private D3D12_PLACED_SUBRESOURCE_FOOTPRINT _footprint;

    /// <summary>The size of <see cref="_readback"/>, in bytes.</summary>
    private ulong _readbackBytes;

    /// <summary>Whether each frame runs while holding <see cref="Direct3D12Device.WarpSubmission"/>, which WARP needs.</summary>
    private readonly bool _serializesFrames;

    /// <summary>The next value to signal on <see cref="_fence"/>.</summary>
    private ulong _nextFenceValue = 1;

    /// <summary>The size of the render target.</summary>
    private PixelSize _size;

    /// <summary>Whether a frame has been rendered into <see cref="_readback"/>. Guarded by <see cref="_gate"/>.</summary>
    private bool _hasFrame;

    /// <summary>Whether the surface has released its GPU objects. Guarded by <see cref="_gate"/>.</summary>
    private bool _isDisposed;

    /// <summary>Creates a render target of the given size, taking over a device and its queue.</summary>
    /// <param name="gpu">The factory, device and queue, which the surface releases.</param>
    /// <param name="size">The initial size of the render target, in physical pixels.</param>
    /// <param name="eviction">Picks the glyphs that leave the Glyph Atlas when it is full.</param>
    /// <exception cref="COMException">Direct3D 12 failed.</exception>
    public Direct3D12OffscreenSurface(Direct3D12Device gpu, PixelSize size, IGlyphEvictionStrategy eviction)
    {
        gpu.Factory->Release();
        _device = gpu.Device;
        _queue = gpu.Queue;
        _serializesFrames = gpu.IsWarp;

        ID3D12CommandAllocator* allocator;
        Direct3D12Surface.ThrowIfFailed(_device->CreateCommandAllocator(D3D12_COMMAND_LIST_TYPE_DIRECT, __uuidof<ID3D12CommandAllocator>(), (void**)&allocator));
        _allocator = allocator;

        ID3D12GraphicsCommandList* commandList;
        Direct3D12Surface.ThrowIfFailed(_device->CreateCommandList(0, D3D12_COMMAND_LIST_TYPE_DIRECT, allocator, null,
            __uuidof<ID3D12GraphicsCommandList>(), (void**)&commandList));
        Direct3D12Surface.ThrowIfFailed(commandList->Close());
        _commandList = commandList;

        var heapDesc = new D3D12_DESCRIPTOR_HEAP_DESC { Type = D3D12_DESCRIPTOR_HEAP_TYPE_RTV, NumDescriptors = TargetCount * 2 };
        ID3D12DescriptorHeap* rtvHeap;
        Direct3D12Surface.ThrowIfFailed(_device->CreateDescriptorHeap(&heapDesc, __uuidof<ID3D12DescriptorHeap>(), (void**)&rtvHeap));
        _rtvHeap = rtvHeap;

        ID3D12Fence* fence;
        Direct3D12Surface.ThrowIfFailed(_device->CreateFence(0, D3D12_FENCE_FLAG_NONE, __uuidof<ID3D12Fence>(), (void**)&fence));
        _fence = fence;
        _fenceEvent = CreateEventW(null, false, false, null);
        _drawList = new DrawListRenderer(_device, Format, SrgbFormat, 1, eviction);

        CreateTargets(size.IsEmpty ? new PixelSize(1, 1) : size);
    }

    /// <inheritdoc/>
    public void WaitUntilReady()
    {
    }

    /// <inheritdoc/>
    public void Render(in FramePacket packet)
    {
        lock (_gate)
        {
            if (packet.Size != _size && !packet.Size.IsEmpty)
            {
                ReleaseTargets();
                CreateTargets(packet.Size);
            }

            Direct3D12Surface.ThrowIfFailed(_allocator->Reset());
            Direct3D12Surface.ThrowIfFailed(_commandList->Reset(_allocator, null));

            var index = _next;
            var target = _targets[index];
            _next = (index + 1) % TargetCount;
            Transition(target, D3D12_RESOURCE_STATE_COPY_SOURCE, D3D12_RESOURCE_STATE_RENDER_TARGET);
            _damage.Add(packet.Damage.Span);
            // Every frame is waited for, so the GPU is idle here.
            if (_drawList.BeginFrame(0, packet))
                _drawList.ReleaseRetired();

            _drawList.Draw(_commandList, RenderTargetView(index), RenderTargetView(TargetCount + index), _size, 0, packet, _damage.Pending(index));
            _damage.MarkDrawn(index);
            Transition(target, D3D12_RESOURCE_STATE_RENDER_TARGET, D3D12_RESOURCE_STATE_COPY_SOURCE);

            var source = new D3D12_TEXTURE_COPY_LOCATION { pResource = target, Type = D3D12_TEXTURE_COPY_TYPE_SUBRESOURCE_INDEX };
            source.SubresourceIndex = 0;
            var destination = new D3D12_TEXTURE_COPY_LOCATION { pResource = _readback, Type = D3D12_TEXTURE_COPY_TYPE_PLACED_FOOTPRINT };
            destination.PlacedFootprint = _footprint;
            _commandList->CopyTextureRegion(&destination, 0, 0, 0, &source, null);
            Direct3D12Surface.ThrowIfFailed(_commandList->Close());

            if (_serializesFrames)
            {
                lock (Direct3D12Device.WarpSubmission)
                    ExecuteAndWait();
            }
            else
            {
                ExecuteAndWait();
            }

            if (_drawList.HasStagingToRelease(0))
                _drawList.ReleaseStaging(0);

            _hasFrame = true;
        }
    }

    /// <inheritdoc/>
    public PictureStatistics Pictures => _drawList.Pictures;

    /// <inheritdoc/>
    public GlyphStatistics Glyphs => _drawList.Glyphs;

    /// <summary>Copies the pixels of the last rendered frame.</summary>
    /// <returns>The frame's pixels, converted to red, green, blue and alpha order.</returns>
    /// <exception cref="InvalidOperationException">No frame has been rendered yet, or the surface was disposed with its window.</exception>
    public FrameImage Capture()
    {
        lock (_gate)
        {
            if (_isDisposed)
                throw new InvalidOperationException("The surface was disposed when its window closed.");

            if (!_hasFrame)
                throw new InvalidOperationException("The surface has not rendered a frame yet.");

            var width = _size.Width;
            var height = _size.Height;
            var pixels = new byte[width * height * 4];
            var rowPitch = (int)_footprint.Footprint.RowPitch;
            var readRange = new D3D12_RANGE { Begin = 0, End = (nuint)_readbackBytes };

            byte* mapped;
            Direct3D12Surface.ThrowIfFailed(_readback->Map(0, &readRange, (void**)&mapped));
            try
            {
                for (var y = 0; y < height; y++)
                {
                    var row = mapped + (y * rowPitch);
                    var offset = y * width * 4;
                    for (var x = 0; x < width; x++)
                    {
                        pixels[offset++] = row[(x * 4) + 2];
                        pixels[offset++] = row[(x * 4) + 1];
                        pixels[offset++] = row[x * 4];
                        pixels[offset++] = row[(x * 4) + 3];
                    }
                }
            }
            finally
            {
                var nothingWritten = new D3D12_RANGE();
                _readback->Unmap(0, &nothingWritten);
            }

            return new FrameImage(_size, pixels);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        lock (_gate)
        {
            _isDisposed = true;
            WaitForIdle();

            ReleaseTargets();
            _drawList.Dispose();
            _commandList->Release();
            _allocator->Release();
            _rtvHeap->Release();
            _fence->Release();
            _queue->Release();
            _device->Release();
            CloseHandle(_fenceEvent);
        }
    }

    /// <summary>Creates the render targets, their views and the readback buffer for a size.</summary>
    /// <param name="size">The size, in physical pixels.</param>
    private void CreateTargets(PixelSize size)
    {
        var textureDesc = new D3D12_RESOURCE_DESC
        {
            Dimension = D3D12_RESOURCE_DIMENSION_TEXTURE2D,
            Width = (ulong)size.Width,
            Height = (uint)size.Height,
            DepthOrArraySize = 1,
            MipLevels = 1,
            Format = TypelessFormat,
            SampleDesc = new DXGI_SAMPLE_DESC(1, 0),
            Layout = D3D12_TEXTURE_LAYOUT_UNKNOWN,
            Flags = D3D12_RESOURCE_FLAG_ALLOW_RENDER_TARGET,
        };
        var defaultHeap = new D3D12_HEAP_PROPERTIES { Type = D3D12_HEAP_TYPE_DEFAULT };
        for (var i = 0; i < TargetCount; i++)
        {
            ID3D12Resource* target;
            Direct3D12Surface.ThrowIfFailed(_device->CreateCommittedResource(&defaultHeap, D3D12_HEAP_FLAG_NONE, &textureDesc,
                D3D12_RESOURCE_STATE_COPY_SOURCE, null, __uuidof<ID3D12Resource>(), (void**)&target));
            _targets[i] = target;
            var viewDesc = new D3D12_RENDER_TARGET_VIEW_DESC { Format = Format, ViewDimension = D3D12_RTV_DIMENSION.D3D12_RTV_DIMENSION_TEXTURE2D };
            _device->CreateRenderTargetView(target, &viewDesc, RenderTargetView(i));
            viewDesc.Format = SrgbFormat;
            _device->CreateRenderTargetView(target, &viewDesc, RenderTargetView(TargetCount + i));
        }

        D3D12_PLACED_SUBRESOURCE_FOOTPRINT footprint;
        ulong totalBytes;
        _device->GetCopyableFootprints(&textureDesc, 0, 1, 0, &footprint, null, null, &totalBytes);
        _footprint = footprint;
        _readbackBytes = totalBytes;

        var bufferDesc = new D3D12_RESOURCE_DESC
        {
            Dimension = D3D12_RESOURCE_DIMENSION_BUFFER,
            Width = totalBytes,
            Height = 1,
            DepthOrArraySize = 1,
            MipLevels = 1,
            Format = DXGI_FORMAT_UNKNOWN,
            SampleDesc = new DXGI_SAMPLE_DESC(1, 0),
            Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR,
        };
        var readbackHeap = new D3D12_HEAP_PROPERTIES { Type = D3D12_HEAP_TYPE_READBACK };
        ID3D12Resource* readback;
        Direct3D12Surface.ThrowIfFailed(_device->CreateCommittedResource(&readbackHeap, D3D12_HEAP_FLAG_NONE, &bufferDesc,
            D3D12_RESOURCE_STATE_COPY_DEST, null, __uuidof<ID3D12Resource>(), (void**)&readback));
        _readback = readback;

        _size = size;
        _damage.Reset(size);
    }

    /// <summary>Gets a render target view.</summary>
    /// <param name="index">The target index for a plain view, or the target count plus the target index for an sRGB view.</param>
    /// <returns>The CPU handle of the view.</returns>
    private D3D12_CPU_DESCRIPTOR_HANDLE RenderTargetView(int index) => new()
    {
        ptr = _rtvHeap->GetCPUDescriptorHandleForHeapStart().ptr + ((uint)index * _device->GetDescriptorHandleIncrementSize(D3D12_DESCRIPTOR_HEAP_TYPE_RTV)),
    };

    /// <summary>Releases the render targets and the readback buffer once the GPU has finished with them.</summary>
    private void ReleaseTargets()
    {
        WaitForIdle();

        for (var i = 0; i < TargetCount; i++)
        {
            _targets[i]->Release();
            _targets[i] = null;
        }
        _readback->Release();
        _readback = null;
    }

    /// <summary>Records a state transition of a render target.</summary>
    /// <param name="target">The render target.</param>
    /// <param name="before">The state it is in.</param>
    /// <param name="after">The state it moves to.</param>
    private void Transition(ID3D12Resource* target, D3D12_RESOURCE_STATES before, D3D12_RESOURCE_STATES after)
    {
        var barrier = D3D12_RESOURCE_BARRIER.InitTransition(target, before, after);
        _commandList->ResourceBarrier(1, &barrier);
    }

    /// <summary>Executes the recorded command list and waits until the GPU has finished it.</summary>
    private void ExecuteAndWait()
    {
        var lists = (ID3D12CommandList*)_commandList;
        _queue->ExecuteCommandLists(1, &lists);
        WaitForIdle();
    }

    /// <summary>Waits until the GPU has finished all submitted work.</summary>
    private void WaitForIdle()
    {
        var value = _nextFenceValue++;
        Direct3D12Surface.ThrowIfFailed(_queue->Signal(_fence, value));
        if (_fence->GetCompletedValue() >= value)
            return;

        Direct3D12Surface.ThrowIfFailed(_fence->SetEventOnCompletion(value, _fenceEvent));
        WaitForSingleObject(_fenceEvent, INFINITE);
    }
}
