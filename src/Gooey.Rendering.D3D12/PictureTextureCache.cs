using System.Runtime.InteropServices;
using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;
using static TerraFX.Interop.DirectX.D3D12_DESCRIPTOR_HEAP_FLAGS;
using static TerraFX.Interop.DirectX.D3D12_DESCRIPTOR_HEAP_TYPE;
using static TerraFX.Interop.DirectX.D3D12_HEAP_FLAGS;
using static TerraFX.Interop.DirectX.D3D12_HEAP_TYPE;
using static TerraFX.Interop.DirectX.D3D12_RESOURCE_DIMENSION;
using static TerraFX.Interop.DirectX.D3D12_RESOURCE_STATES;
using static TerraFX.Interop.DirectX.D3D12_TEXTURE_COPY_TYPE;
using static TerraFX.Interop.DirectX.D3D12_TEXTURE_LAYOUT;
using static TerraFX.Interop.DirectX.DXGI_FORMAT;
using static TerraFX.Interop.Windows.Windows;

namespace Gooey.Rendering.D3D12;

/// <summary>The textures of a surface: one for each picture its latest frame names, uploaded when the picture is first drawn or has new pixels.</summary>
/// <remarks>
/// <para>
/// <see cref="BeginFrame"/> lets go of the textures of pictures the frame names no more, which
/// <see cref="ReleaseRetired"/> releases once the GPU has finished the frames before. <see cref="Upload"/> then brings
/// the textures of the Images to draw up to date, copying through the upload buffer of the frame's slot. The smaller
/// levels of a texture are made only for a picture that is drawn scaled down.
/// </para>
/// <para>
/// A frame that names the pictures of the frame before allocates nothing once the upload buffers are large enough, also
/// when it uploads new pixels of them. An upload buffer that grew past <see cref="KeptStagingBytes"/> to fill new
/// textures is released after the frame; one that only carries new pixels, frame after frame, is kept.
/// </para>
/// </remarks>
internal sealed unsafe class PictureTextureCache : IDisposable
{
    /// <summary>The most memory an upload buffer or the scratch pixels keep after a frame that made new textures.</summary>
    public const long KeptStagingBytes = 32L * 1024 * 1024;

    /// <summary>The number of descriptors the heap holds before it first grows.</summary>
    private const int InitialDescriptors = 16;

    /// <summary>The size of the smallest upload buffer, in bytes.</summary>
    private const long SmallestUploadBytes = 256 * 1024;

    /// <summary>The distance between two rows of pixels in an upload buffer is a multiple of this, in bytes.</summary>
    private const long RowAlignment = TerraFX.Interop.DirectX.D3D12.D3D12_TEXTURE_DATA_PITCH_ALIGNMENT;

    /// <summary>Each level starts at a multiple of this in an upload buffer, in bytes.</summary>
    private const long LevelAlignment = TerraFX.Interop.DirectX.D3D12.D3D12_TEXTURE_DATA_PLACEMENT_ALIGNMENT;

    /// <summary>The device that owns every object.</summary>
    private readonly ID3D12Device* _device;

    /// <summary>What is held of each picture the latest frame names.</summary>
    private readonly Dictionary<Picture, PictureTexture> _textures = [];

    /// <summary>The textures let go of, which frames the GPU has not finished may still read.</summary>
    private readonly List<PictureTexture> _retired = [];

    /// <summary>The textures the frame being recorded brings up to date.</summary>
    private readonly List<PictureTexture> _pending = [];

    /// <summary>The places in the descriptor heap that held a texture released since.</summary>
    private readonly Stack<int> _freeDescriptors = new();

    /// <summary>The upload buffer of each slot, or <see cref="nint.Zero"/> while it has none.</summary>
    private readonly nint[] _uploads;

    /// <summary>The mapped memory of each slot's upload buffer.</summary>
    private readonly nint[] _mapped;

    /// <summary>The size of each slot's upload buffer, in bytes.</summary>
    private readonly long[] _uploadBytes;

    /// <summary>The shader-visible heap of the textures' shader resource views.</summary>
    private ID3D12DescriptorHeap* _heap;

    /// <summary>A heap that a larger one replaced, which frames the GPU has not finished may still read, or <see langword="null"/>.</summary>
    private ID3D12DescriptorHeap* _retiredHeap;

    /// <summary>The number of descriptors <see cref="_heap"/> holds.</summary>
    private int _heapCapacity;

    /// <summary>The number of places in the heap that have been used at least once.</summary>
    private int _usedDescriptors;

    /// <summary>Where the smaller levels of a picture are made before they are copied into an upload buffer.</summary>
    private Rgba32[] _scratch = [];

    /// <summary>The number of the frame being recorded, counting calls of <see cref="BeginFrame"/>.</summary>
    private long _frame;

    /// <summary>Whether the frame being recorded made a texture.</summary>
    private bool _madeTextures;

    /// <summary>The number of pictures the frame being recorded copied pixels of.</summary>
    private int _uploadCount;

    /// <summary>The bytes of pixels the frame being recorded copied.</summary>
    private long _uploadedBytes;

    /// <summary>The number of textures held.</summary>
    private int _textureCount;

    /// <summary>The bytes of pixels the textures held have room for.</summary>
    private long _textureBytes;

    /// <summary>Creates an empty cache.</summary>
    /// <param name="device">The device that creates and owns every GPU object of the cache.</param>
    /// <param name="slotCount">The number of frames that may be in flight at once.</param>
    /// <exception cref="COMException">Direct3D 12 failed.</exception>
    public PictureTextureCache(ID3D12Device* device, int slotCount)
    {
        _device = device;
        _uploads = new nint[slotCount];
        _mapped = new nint[slotCount];
        _uploadBytes = new long[slotCount];
        _heap = CreateHeap(InitialDescriptors);
        _heapCapacity = InitialDescriptors;
    }

    /// <summary>Gets the shader-visible heap that holds the shader resource view of every texture.</summary>
    public ID3D12DescriptorHeap* Heap => _heap;

    /// <summary>Gets what the cache holds, and what the frame being recorded uploaded.</summary>
    public PictureStatistics Statistics
    {
        get
        {
            var staging = (long)_scratch.Length * sizeof(Rgba32);
            foreach (var bytes in _uploadBytes)
                staging += bytes;

            return new PictureStatistics(_uploadCount, _uploadedBytes, _textureCount, _textureBytes, staging);
        }
    }

    /// <summary>Starts a frame: takes note of the pictures it names, and lets go of what is held of all others.</summary>
    /// <param name="images">Every Image quad of the frame, whether or not it is redrawn.</param>
    /// <returns><see langword="true"/> when <see cref="ReleaseRetired"/> must be called before the frame is recorded.</returns>
    /// <exception cref="COMException">Direct3D 12 failed.</exception>
    public bool BeginFrame(ReadOnlySpan<ImageQuad> images)
    {
        _frame++;
        _uploadCount = 0;
        _uploadedBytes = 0;
        _madeTextures = false;

        var named = 0;
        foreach (ref readonly var image in images)
        {
            ref var texture = ref CollectionsMarshal.GetValueRefOrAddDefault(_textures, image.Picture, out _);
            texture ??= new PictureTexture(image.Picture);
            if (texture.LastFrame != _frame)
            {
                texture.LastFrame = _frame;
                named++;
            }
        }

        if (named < _textures.Count)
        {
            foreach (var (picture, texture) in _textures)
            {
                if (texture.LastFrame == _frame)
                    continue;

                _textures.Remove(picture);
                if (texture.Texture is not null)
                    _retired.Add(texture);
            }
        }

        if (_textures.Count > _heapCapacity)
            GrowHeap(Math.Max(_textures.Count, _heapCapacity * 2));

        return _retired.Count > 0 || _retiredHeap is not null;
    }

    /// <summary>Releases what was let go of. The GPU must have finished every frame submitted so far.</summary>
    public void ReleaseRetired()
    {
        foreach (var texture in _retired)
        {
            texture.Texture->Release();
            texture.Texture = null;
            _freeDescriptors.Push(texture.Descriptor);
            _textureCount--;
            _textureBytes -= Bytes(texture.Picture);
        }

        _retired.Clear();

        if (_retiredHeap is not null)
        {
            _retiredHeap->Release();
            _retiredHeap = null;
        }
    }

    /// <summary>Records the uploads that the Images to draw need.</summary>
    /// <param name="list">The command list, open for recording, before any draw that reads the textures.</param>
    /// <param name="slot">The slot whose upload buffer the GPU has finished reading.</param>
    /// <param name="images">The Image quads to draw, each named by the last <see cref="BeginFrame"/>.</param>
    /// <exception cref="COMException">Direct3D 12 failed.</exception>
    public void Upload(ID3D12GraphicsCommandList* list, int slot, ReadOnlySpan<ImageQuad> images)
    {
        foreach (ref readonly var image in images)
        {
            var texture = _textures[image.Picture];
            var size = image.Picture.Size;
            var shrinks = image.Bounds.Width < size.Width || image.Bounds.Height < size.Height;
            if (!texture.IsPending)
            {
                if (texture.Version >= image.Version && (!shrinks || texture.SmallerLevelsVersion >= texture.Version))
                    continue;

                texture.IsPending = true;
                texture.Newest = image;
                texture.NeedsSmallerLevels = shrinks;
                _pending.Add(texture);
            }
            else
            {
                if (image.Version > texture.Newest.Version)
                    texture.Newest = image;

                texture.NeedsSmallerLevels |= shrinks;
            }
        }

        if (_pending.Count == 0)
            return;

        var total = 0L;
        foreach (var texture in _pending)
        {
            var (first, end) = LevelsToCopy(texture);
            for (var level = first; level < end; level++)
                total = Align(total, LevelAlignment) + LevelBytes(MipLevels.Size(texture.Picture.Size, level));
        }

        ReserveUpload(slot, total);

        var offset = 0L;
        foreach (var texture in _pending)
            offset = Record(list, slot, offset, texture);

        _pending.Clear();
    }

    /// <summary>Gets whether <see cref="ReleaseStaging"/> would release memory that the frame being recorded uses.</summary>
    /// <param name="slot">The slot of the frame.</param>
    /// <returns><see langword="true"/> when the frame made textures through more memory than the cache keeps.</returns>
    public bool HasStagingToRelease(int slot) => _madeTextures && (_uploadBytes[slot] > KeptStagingBytes || (long)_scratch.Length * sizeof(Rgba32) > KeptStagingBytes);

    /// <summary>Releases the upload memory that grew large to fill new textures. The GPU must have finished the frame of the slot.</summary>
    /// <param name="slot">The slot.</param>
    public void ReleaseStaging(int slot)
    {
        if (_uploadBytes[slot] > KeptStagingBytes)
            ReleaseUpload(slot);

        if ((long)_scratch.Length * sizeof(Rgba32) > KeptStagingBytes)
            _scratch = [];
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var texture in _textures.Values)
        {
            if (texture.Texture is not null)
                _retired.Add(texture);
        }

        _textures.Clear();
        ReleaseRetired();
        for (var slot = 0; slot < _uploads.Length; slot++)
            ReleaseUpload(slot);

        _heap->Release();
    }

    /// <summary>Gets the shader resource view of the texture of a picture that was uploaded and that the last <see cref="BeginFrame"/> named.</summary>
    /// <param name="picture">The picture.</param>
    /// <returns>The GPU handle of the view in <see cref="Heap"/>.</returns>
    public D3D12_GPU_DESCRIPTOR_HANDLE View(Picture picture) => new()
    {
        ptr = _heap->GetGPUDescriptorHandleForHeapStart().ptr + ((ulong)_textures[picture].Descriptor * _device->GetDescriptorHandleIncrementSize(D3D12_DESCRIPTOR_HEAP_TYPE_CBV_SRV_UAV)),
    };

    /// <summary>Gets the levels a pending texture copies.</summary>
    /// <param name="texture">The texture.</param>
    /// <returns>The first level copied, and the one after the last.</returns>
    private static (int First, int End) LevelsToCopy(PictureTexture texture)
    {
        var first = texture.Version < texture.Newest.Version ? 0 : 1;
        var end = texture.NeedsSmallerLevels && texture.SmallerLevelsVersion < texture.Newest.Version ? MipLevels.Count(texture.Picture.Size) : 1;

        return (first, end);
    }

    /// <summary>Gets the bytes the pixels of every level of a picture take.</summary>
    /// <param name="picture">The picture.</param>
    /// <returns>The bytes.</returns>
    private static long Bytes(Picture picture) => MipLevels.Pixels(picture.Size, 0) * sizeof(Rgba32);

    /// <summary>Gets the bytes a level takes in an upload buffer.</summary>
    /// <param name="size">The size of the level.</param>
    /// <returns>The bytes, with the padding between its rows.</returns>
    private static long LevelBytes(PixelSize size) => Align((long)size.Width * sizeof(Rgba32), RowAlignment) * size.Height;

    /// <summary>Rounds an offset up to a multiple.</summary>
    /// <param name="value">The offset.</param>
    /// <param name="alignment">The multiple, a power of two.</param>
    /// <returns>The rounded offset.</returns>
    private static long Align(long value, long alignment) => (value + alignment - 1) & ~(alignment - 1);

    /// <summary>Copies the levels of a pending texture into an upload buffer, and records their copies into the texture.</summary>
    /// <param name="list">The command list, open for recording.</param>
    /// <param name="slot">The slot.</param>
    /// <param name="offset">The first free byte of the slot's upload buffer.</param>
    /// <param name="texture">The texture.</param>
    /// <returns>The first free byte afterwards.</returns>
    private long Record(ID3D12GraphicsCommandList* list, int slot, long offset, PictureTexture texture)
    {
        var size = texture.Picture.Size;
        var (first, end) = LevelsToCopy(texture);
        if (texture.Texture is null)
            Create(texture);
        else
            Transition(list, texture.Texture, D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE, D3D12_RESOURCE_STATE_COPY_DEST);

        var pixels = texture.Newest.Pixels.Span;
        if (first == 0)
            offset = CopyLevel(list, slot, offset, texture.Texture, 0, size, pixels);

        if (end > 1)
        {
            var needed = (int)MipLevels.Pixels(size, 1);
            if (_scratch.Length < needed)
                _scratch = GC.AllocateUninitializedArray<Rgba32>(needed);

            var source = pixels;
            var sourceSize = size;
            var start = 0;
            for (var level = 1; level < end; level++)
            {
                var levelSize = MipLevels.Size(size, level);
                var destination = _scratch.AsSpan(start, levelSize.Width * levelSize.Height);
                MipLevels.Halve(source, sourceSize, destination);
                offset = CopyLevel(list, slot, offset, texture.Texture, level, levelSize, destination);
                source = destination;
                sourceSize = levelSize;
                start += destination.Length;
            }

            texture.SmallerLevelsVersion = texture.Newest.Version;
        }

        Transition(list, texture.Texture, D3D12_RESOURCE_STATE_COPY_DEST, D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);
        texture.Version = texture.Newest.Version;
        texture.IsPending = false;
        texture.Newest = default;
        _uploadCount++;

        return offset;
    }

    /// <summary>Copies one level into an upload buffer, and records its copy into a texture.</summary>
    /// <param name="list">The command list, open for recording.</param>
    /// <param name="slot">The slot.</param>
    /// <param name="offset">The first free byte of the slot's upload buffer.</param>
    /// <param name="texture">The texture, in the copy destination state.</param>
    /// <param name="level">The level.</param>
    /// <param name="size">The size of the level.</param>
    /// <param name="pixels">The pixels of the level.</param>
    /// <returns>The first free byte afterwards.</returns>
    private long CopyLevel(ID3D12GraphicsCommandList* list, int slot, long offset, ID3D12Resource* texture, int level, PixelSize size, ReadOnlySpan<Rgba32> pixels)
    {
        offset = Align(offset, LevelAlignment);
        var rowPitch = Align((long)size.Width * sizeof(Rgba32), RowAlignment);
        var memory = (byte*)_mapped[slot] + offset;
        for (var y = 0; y < size.Height; y++)
            pixels.Slice(y * size.Width, size.Width).CopyTo(new Span<Rgba32>(memory + (y * rowPitch), size.Width));

        var source = new D3D12_TEXTURE_COPY_LOCATION { pResource = (ID3D12Resource*)_uploads[slot], Type = D3D12_TEXTURE_COPY_TYPE_PLACED_FOOTPRINT };
        source.PlacedFootprint = new D3D12_PLACED_SUBRESOURCE_FOOTPRINT
        {
            Offset = (ulong)offset,
            Footprint = new D3D12_SUBRESOURCE_FOOTPRINT
            {
                Format = DXGI_FORMAT_R8G8B8A8_UNORM,
                Width = (uint)size.Width,
                Height = (uint)size.Height,
                Depth = 1,
                RowPitch = (uint)rowPitch,
            },
        };
        var destination = new D3D12_TEXTURE_COPY_LOCATION { pResource = texture, Type = D3D12_TEXTURE_COPY_TYPE_SUBRESOURCE_INDEX };
        destination.SubresourceIndex = (uint)level;
        list->CopyTextureRegion(&destination, 0, 0, 0, &source, null);
        _uploadedBytes += (long)pixels.Length * sizeof(Rgba32);

        return offset + (rowPitch * size.Height);
    }

    /// <summary>Creates the texture of a picture, in the copy destination state, and its shader resource view.</summary>
    /// <param name="texture">What is held of the picture.</param>
    private void Create(PictureTexture texture)
    {
        var size = texture.Picture.Size;
        var desc = new D3D12_RESOURCE_DESC
        {
            Dimension = D3D12_RESOURCE_DIMENSION_TEXTURE2D,
            Width = (ulong)size.Width,
            Height = (uint)size.Height,
            DepthOrArraySize = 1,
            MipLevels = (ushort)MipLevels.Count(size),
            Format = DXGI_FORMAT_R8G8B8A8_UNORM,
            SampleDesc = new DXGI_SAMPLE_DESC(1, 0),
            Layout = D3D12_TEXTURE_LAYOUT_UNKNOWN,
        };
        var heap = new D3D12_HEAP_PROPERTIES { Type = D3D12_HEAP_TYPE_DEFAULT };
        ID3D12Resource* resource;
        Direct3D12Surface.ThrowIfFailed(_device->CreateCommittedResource(&heap, D3D12_HEAP_FLAG_NONE, &desc,
            D3D12_RESOURCE_STATE_COPY_DEST, null, __uuidof<ID3D12Resource>(), (void**)&resource));

        texture.Texture = resource;
        texture.Descriptor = _freeDescriptors.TryPop(out var free) ? free : _usedDescriptors++;
        CreateView(_heap, texture);
        _textureCount++;
        _textureBytes += Bytes(texture.Picture);
        _madeTextures = true;
    }

    /// <summary>Creates the shader resource view of a texture at its place in a heap.</summary>
    /// <param name="heap">The heap.</param>
    /// <param name="texture">The texture.</param>
    private void CreateView(ID3D12DescriptorHeap* heap, PictureTexture texture)
    {
        var handle = heap->GetCPUDescriptorHandleForHeapStart();
        handle.ptr += (nuint)texture.Descriptor * _device->GetDescriptorHandleIncrementSize(D3D12_DESCRIPTOR_HEAP_TYPE_CBV_SRV_UAV);
        _device->CreateShaderResourceView(texture.Texture, null, handle);
    }

    /// <summary>Replaces the descriptor heap with a larger one, holding the views of the textures at the same places.</summary>
    /// <param name="capacity">The number of descriptors of the new heap.</param>
    private void GrowHeap(int capacity)
    {
        var heap = CreateHeap(capacity);
        foreach (var texture in _textures.Values)
        {
            if (texture.Texture is not null)
                CreateView(heap, texture);
        }

        // Only one frame is started between two calls of ReleaseRetired, so no earlier heap is waiting.
        _retiredHeap = _heap;
        _heap = heap;
        _heapCapacity = capacity;
    }

    /// <summary>Creates a shader-visible descriptor heap.</summary>
    /// <param name="capacity">The number of descriptors.</param>
    /// <returns>The heap.</returns>
    private ID3D12DescriptorHeap* CreateHeap(int capacity)
    {
        var desc = new D3D12_DESCRIPTOR_HEAP_DESC
        {
            Type = D3D12_DESCRIPTOR_HEAP_TYPE_CBV_SRV_UAV,
            NumDescriptors = (uint)capacity,
            Flags = D3D12_DESCRIPTOR_HEAP_FLAG_SHADER_VISIBLE,
        };
        ID3D12DescriptorHeap* heap;
        Direct3D12Surface.ThrowIfFailed(_device->CreateDescriptorHeap(&desc, __uuidof<ID3D12DescriptorHeap>(), (void**)&heap));

        return heap;
    }

    /// <summary>Makes the upload buffer of a slot hold a number of bytes.</summary>
    /// <param name="slot">The slot whose upload buffer the GPU has finished reading.</param>
    /// <param name="bytes">The number of bytes.</param>
    private void ReserveUpload(int slot, long bytes)
    {
        if (bytes <= _uploadBytes[slot])
            return;

        var capacity = Math.Max(Math.Max(bytes, _uploadBytes[slot] * 2), SmallestUploadBytes);
        ReleaseUpload(slot);
        var buffer = UploadBuffer.Create(_device, capacity, out var mapped);
        _uploads[slot] = (nint)buffer;
        _mapped[slot] = (nint)mapped;
        _uploadBytes[slot] = capacity;
    }

    /// <summary>Releases the upload buffer of a slot, if it has one.</summary>
    /// <param name="slot">The slot.</param>
    private void ReleaseUpload(int slot)
    {
        if (_uploads[slot] == 0)
            return;

        ((ID3D12Resource*)_uploads[slot])->Release();
        _uploads[slot] = 0;
        _mapped[slot] = 0;
        _uploadBytes[slot] = 0;
    }

    /// <summary>Records a state transition of every level of a texture.</summary>
    /// <param name="list">The command list, open for recording.</param>
    /// <param name="texture">The texture.</param>
    /// <param name="before">The state it is in.</param>
    /// <param name="after">The state it moves to.</param>
    private static void Transition(ID3D12GraphicsCommandList* list, ID3D12Resource* texture, D3D12_RESOURCE_STATES before, D3D12_RESOURCE_STATES after)
    {
        var barrier = D3D12_RESOURCE_BARRIER.InitTransition(texture, before, after);
        list->ResourceBarrier(1, &barrier);
    }
}
