using System.Runtime.InteropServices;
using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;
using static TerraFX.Interop.DirectX.D3D_PRIMITIVE_TOPOLOGY;
using static TerraFX.Interop.DirectX.D3D_ROOT_SIGNATURE_VERSION;
using static TerraFX.Interop.DirectX.D3D12;
using static TerraFX.Interop.DirectX.D3D12_BLEND;
using static TerraFX.Interop.DirectX.D3D12_BLEND_OP;
using static TerraFX.Interop.DirectX.D3D12_CULL_MODE;
using static TerraFX.Interop.DirectX.D3D12_DESCRIPTOR_HEAP_FLAGS;
using static TerraFX.Interop.DirectX.D3D12_DESCRIPTOR_HEAP_TYPE;
using static TerraFX.Interop.DirectX.D3D12_DESCRIPTOR_RANGE_TYPE;
using static TerraFX.Interop.DirectX.D3D12_FILL_MODE;
using static TerraFX.Interop.DirectX.D3D12_HEAP_FLAGS;
using static TerraFX.Interop.DirectX.D3D12_HEAP_TYPE;
using static TerraFX.Interop.DirectX.D3D12_LOGIC_OP;
using static TerraFX.Interop.DirectX.D3D12_PRIMITIVE_TOPOLOGY_TYPE;
using static TerraFX.Interop.DirectX.D3D12_RESOURCE_DIMENSION;
using static TerraFX.Interop.DirectX.D3D12_RESOURCE_STATES;
using static TerraFX.Interop.DirectX.D3D12_ROOT_PARAMETER_TYPE;
using static TerraFX.Interop.DirectX.D3D12_ROOT_SIGNATURE_FLAGS;
using static TerraFX.Interop.DirectX.D3D12_SRV_DIMENSION;
using static TerraFX.Interop.DirectX.D3D12_SHADER_VISIBILITY;
using static TerraFX.Interop.DirectX.D3D12_TEXTURE_COPY_TYPE;
using static TerraFX.Interop.DirectX.D3D12_TEXTURE_LAYOUT;
using static TerraFX.Interop.DirectX.DirectX;
using static TerraFX.Interop.DirectX.DXGI_FORMAT;
using static TerraFX.Interop.Windows.Windows;

namespace Gooey.Rendering.D3D12;

/// <summary>Draws a frame's Glyph Runs as instanced quads textured from the <see cref="GlyphAtlas"/>, blended in linear light (ADR-0002).</summary>
/// <remarks>
/// <para>
/// Glyphs are drawn into a render target view with an <c>_SRGB</c> format, so the GPU decodes the pixels below to linear
/// light, blends, and encodes the result again: an antialiased edge then has the same weight in dark text on a light
/// background as in light text on a dark one. Text colors are gamma-encoded sRGB like every <see cref="Color"/>
/// (ADR-0027), and the shader decodes them.
/// </para>
/// <para>
/// A glyph from a color page keeps its own colors, which the Text color never tints; only the opacity of the Text color
/// fades it. Which page a glyph is in travels in its atlas coordinates, so one Glyph Run, and one draw call, mixes
/// plain and color glyphs.
/// </para>
/// <para>
/// For each frame a surface calls <see cref="BeginFrame"/>. <see cref="Prepare"/> then turns the glyphs of the runs to
/// draw into quads in the slot's persistently mapped upload buffer and records the upload of glyphs new to the atlas;
/// <see cref="Draw"/> draws runs of them. A frame allocates nothing and uploads nothing once its glyphs are in the atlas
/// and the buffers are large enough. A surface uses one slot per frame in flight and must only begin a frame in a slot
/// whose previous frame the GPU has finished.
/// </para>
/// <para>
/// A frame that needs more glyphs than the atlas holds is prepared in several passes: <see cref="Prepare"/> stops
/// where no more room can be made, the caller records the draws of what it prepared, and the next call goes on from
/// there, over room that earlier glyphs leave.
/// </para>
/// <para>
/// The textures of the atlas are only written by copies recorded into command lists, between transitions out of and
/// back into the pixel shader resource state, so the GPU orders each write after the draws recorded or submitted before
/// it, whether of this frame or of one still in flight. The only memory the CPU writes for those copies is the staging
/// memory of the slot.
/// </para>
/// </remarks>
internal sealed unsafe class GlyphRenderer : IDisposable
{
    /// <summary>The number of glyph quads an upload buffer holds before it first grows.</summary>
    private const int InitialCapacity = 1024;

    /// <summary>The distance between the horizontal atlas coordinates of one page and the next, which the shader divides by.</summary>
    private const int PageStride = 4096;

    /// <summary>The number of descriptors of the atlas: the coverage page and every color page.</summary>
    private const int PageSlots = 1 + GlyphAtlas.MaxColorPages;

    /// <summary>The size of the smallest staging buffer, in bytes.</summary>
    private const long SmallestStagingBytes = 256 * 1024;

    /// <summary>The largest staging buffer a slot keeps after a frame, in bytes. A larger one is released.</summary>
    private const long KeptStagingBytes = 4 * 1024 * 1024;

    /// <summary>
    /// The shader. Each quad covers whole pixels and reads the atlas one texel per pixel, since the subpixel offset is
    /// already in the rasterized glyph. Coverage gets the enhanced contrast curve of Direct2D, at 0.5, so stems that
    /// blending in linear light makes lighter keep the weight Skia gives them. Color pages hold premultiplied
    /// gamma-encoded pixels, which are turned into straight alpha and linear light for the same blending.
    /// </summary>
    private const string Common = """
        cbuffer Constants : register(b0) { float2 Viewport; };
        Texture2D<float> Atlas : register(t0);
        Texture2D<float4> Color0 : register(t1);
        Texture2D<float4> Color1 : register(t2);
        Texture2D<float4> Color2 : register(t3);
        Texture2D<float4> Color3 : register(t4);
        static const float EnhancedContrast = 0.5;
        struct VertexInput { float4 rect : RECT; float4 uv : UV; float4 color : COLOR; uint clip : CLIP; uint vertex : SV_VertexID; };
        struct PixelInput { float4 position : SV_Position; float2 uv : UV; nointerpolation float4 color : COLOR; nointerpolation uint page : PAGE; nointerpolation uint clip : CLIP; };
        float3 ToLinear(float3 c)
        {
            float3 magnitude = abs(c);
            return sign(c) * (magnitude <= 0.04045 ? magnitude / 12.92 : pow((magnitude + 0.055) / 1.055, 2.4));
        }
        """;

    /// <summary>The code of the vertex shader, which has no use for the clips.</summary>
    private const string VertexCode = """
        PixelInput vs(VertexInput input)
        {
            float2 corner = float2(input.vertex & 1, input.vertex >> 1);
            float2 position = input.rect.xy + corner * input.rect.zw;
            PixelInput output;
            output.position = float4(position / Viewport * float2(2, -2) + float2(-1, 1), 0, 1);
            output.page = (uint)(input.uv.x / 4096);
            output.uv = lerp(input.uv.xy, input.uv.zw, corner) - float2(output.page * 4096, 0);
            output.color = float4(ToLinear(input.color.rgb), input.color.a);
            output.clip = input.clip;
            return output;
        }
        """;

    /// <summary>The code of the pixel shader, which clips its pixels.</summary>
    private const string PixelCode = """
        float4 ps(PixelInput input) : SV_Target
        {
            float clip = ClipCoverage(input.clip, input.position.xy);
            if (input.page != 0)
            {
                int3 texel = int3(input.uv, 0);
                float4 picture = input.page == 1 ? Color0.Load(texel) : input.page == 2 ? Color1.Load(texel)
                    : input.page == 3 ? Color2.Load(texel) : Color3.Load(texel);
                float3 straight = picture.a > 0 ? picture.rgb / picture.a : 0;
                return float4(ToLinear(straight), picture.a * input.color.a * clip);
            }
            float coverage = Atlas.Load(int3(input.uv, 0));
            coverage = coverage * (EnhancedContrast + 1) / (coverage * EnhancedContrast + 1);
            return float4(input.color.rgb, input.color.a * coverage * clip);
        }
        """;

    /// <summary>Gets the source of the vertex shader.</summary>
    private static byte[] VertexSource { get; } = System.Text.Encoding.UTF8.GetBytes(Common + VertexCode);

    /// <summary>Gets the source of the pixel shader of frames without clips.</summary>
    private static byte[] PixelSource { get; } = ClipShader.Without(Common + PixelCode);

    /// <summary>Gets the source of the pixel shader of frames with clips, which clips its pixels.</summary>
    private static byte[] ClippedPixelSource { get; } = ClipShader.With(Common + PixelCode);

    /// <summary>The device that owns every object.</summary>
    private readonly ID3D12Device* _device;

    /// <summary>The root signature: the viewport size as root constants, and the atlas pages as a descriptor table.</summary>
    private readonly ID3D12RootSignature* _rootSignature;

    /// <summary>The pipeline that draws glyph quads with straight-alpha blending into an sRGB view.</summary>
    private readonly ID3D12PipelineState* _pipeline;

    /// <summary>The pipeline of frames with clips, created when the first one needs it.</summary>
    private ID3D12PipelineState* _clippedPipeline;

    /// <summary>The format of the render target views the pipelines draw into.</summary>
    private readonly DXGI_FORMAT _targetFormat;

    /// <summary>The shader-visible heap that holds the shader resource view of each atlas page, null for pages not added yet.</summary>
    private readonly ID3D12DescriptorHeap* _srvHeap;

    /// <summary>The GPU objects of each atlas page added so far, by its index.</summary>
    private readonly PageResources[] _pages = new PageResources[PageSlots];

    /// <summary>The atlas, whose pages are copied into the textures of <see cref="_pages"/>.</summary>
    private readonly GlyphAtlas _atlas;

    /// <summary>The staging buffer of each slot, which new atlas pixels are copied through.</summary>
    private readonly Staging[] _staging;

    /// <summary>The staging buffers of each slot that larger ones replaced, which its frame may still copy from.</summary>
    private readonly List<nint>[] _retired;

    /// <summary>The glyphs the atlas had rasterized when the frame began.</summary>
    private long _rasterizedBefore;

    /// <summary>The glyphs the atlas had evicted when the frame began.</summary>
    private long _evictedBefore;

    /// <summary>The bytes of atlas pixels the frame has copied.</summary>
    private long _uploadedBytes;

    /// <summary>The number of times the frame has had to draw before it could prepare more.</summary>
    private int _extraPasses;

    /// <summary>The instance upload buffer of each slot.</summary>
    private readonly ID3D12Resource*[] _buffers;

    /// <summary>The mapped memory of each slot's instance upload buffer.</summary>
    private readonly GlyphInstance*[] _mapped;

    /// <summary>The number of glyph quads each slot's upload buffer holds.</summary>
    private readonly int[] _capacities;

    /// <summary>For each slot, the first quad of each Glyph Run followed by the run's number of quads.</summary>
    private readonly int[][] _runRanges;

    /// <summary>The vertex shader, compiled once per process.</summary>
    private static readonly CompiledShader _vertexShader = new(static () => QuadRenderer.Compile(VertexSource, "vs"u8, "vs_5_0"u8));

    /// <summary>The pixel shader, compiled once per process.</summary>
    private static readonly CompiledShader _pixelShader = new(static () => QuadRenderer.Compile(PixelSource, "ps"u8, "ps_5_0"u8));

    /// <summary>The pixel shader of frames with clips, compiled when the first one needs it.</summary>
    private static readonly CompiledShader _clippedPixelShader = new(static () => QuadRenderer.Compile(ClippedPixelSource, "ps"u8, "ps_5_0"u8));

    /// <summary>Creates a glyph renderer with an empty atlas, ready to draw into any slot.</summary>
    /// <param name="device">The device that creates and owns every GPU object of the renderer.</param>
    /// <param name="srgbFormat">The <c>_SRGB</c> format of the render target views glyphs are drawn into.</param>
    /// <param name="slotCount">The number of frames that may be in flight at once.</param>
    /// <param name="eviction">Picks the glyphs that leave the atlas when it is full.</param>
    /// <exception cref="COMException">Direct3D 12 or DirectWrite failed.</exception>
    /// <exception cref="InvalidOperationException">The shader did not compile.</exception>
    public GlyphRenderer(ID3D12Device* device, DXGI_FORMAT srgbFormat, int slotCount, IGlyphEvictionStrategy eviction)
    {
        // The input layout reads GlyphInstance's fields at fixed offsets, so a change to Rect or Color must fail loudly here.
        if (sizeof(GlyphInstance) != 52)
            throw new InvalidOperationException($"A glyph instance is {sizeof(GlyphInstance)} bytes, but the glyph input layout expects 52.");

        _device = device;
        _rootSignature = CreateRootSignature();
        _targetFormat = srgbFormat;
        _pipeline = CreatePipeline(srgbFormat, _pixelShader);

        var heapDesc = new D3D12_DESCRIPTOR_HEAP_DESC
        {
            Type = D3D12_DESCRIPTOR_HEAP_TYPE_CBV_SRV_UAV,
            NumDescriptors = PageSlots,
            Flags = D3D12_DESCRIPTOR_HEAP_FLAG_SHADER_VISIBLE,
        };
        ID3D12DescriptorHeap* srvHeap;
        Direct3D12Surface.ThrowIfFailed(_device->CreateDescriptorHeap(&heapDesc, __uuidof<ID3D12DescriptorHeap>(), (void**)&srvHeap));
        _srvHeap = srvHeap;

        // Every descriptor of the table must be valid, so the color pages not added yet get null views.
        var view = new D3D12_SHADER_RESOURCE_VIEW_DESC
        {
            Format = DXGI_FORMAT_B8G8R8A8_UNORM,
            ViewDimension = D3D12_SRV_DIMENSION_TEXTURE2D,
            Shader4ComponentMapping = D3D12_DEFAULT_SHADER_4_COMPONENT_MAPPING,
        };
        view.Texture2D.MipLevels = 1;
        for (var page = 1; page < PageSlots; page++)
            _device->CreateShaderResourceView(null, &view, PageDescriptor(page));

        _atlas = new GlyphAtlas(eviction);
        CreatePage(0);

        _buffers = new ID3D12Resource*[slotCount];
        _mapped = new GlyphInstance*[slotCount];
        _capacities = new int[slotCount];
        _runRanges = new int[slotCount][];
        for (var slot = 0; slot < slotCount; slot++)
        {
            CreateInstanceBuffer(slot, InitialCapacity);
            _runRanges[slot] = new int[32];
        }

        _staging = new Staging[slotCount];
        _retired = new List<nint>[slotCount];
        for (var slot = 0; slot < slotCount; slot++)
            _retired[slot] = [];
    }

    /// <summary>Gets or sets the GPU address of the clips of the frame being drawn, which the pixel shader reads.</summary>
    public ulong ClipAddress { get; set; }

    /// <summary>Compiles the shaders once per process, if no earlier call did, so creating a renderer later skips that work.</summary>
    /// <exception cref="InvalidOperationException">A shader did not compile.</exception>
    internal static void CompileShaders()
    {
        _ = _vertexShader.Bytecode;
        _ = _pixelShader.Bytecode;
    }

    /// <summary>Gets what the atlas holds, and what the frame begun last did to it.</summary>
    public GlyphStatistics Statistics
    {
        get
        {
            var textureBytes = 0L;
            for (var i = 0; i < _atlas.PageCount; i++)
            {
                var page = _atlas.GetPage(i);
                textureBytes += (long)page.Size * page.Size * page.BytesPerPixel;
            }

            var stagingBytes = 0L;
            foreach (var staging in _staging)
                stagingBytes += staging.Capacity;

            return new GlyphStatistics((int)(_atlas.Rasterized - _rasterizedBefore), (int)(_atlas.Evicted - _evictedBefore), _uploadedBytes,
                _extraPasses, _atlas.PageCount, textureBytes, stagingBytes);
        }
    }

    /// <summary>Starts a frame in a slot.</summary>
    /// <param name="slot">The slot, whose previous frame the GPU has finished.</param>
    public void BeginFrame(int slot)
    {
        ReleaseRetired(slot);
        _staging[slot].Used = 0;
        _rasterizedBefore = _atlas.Rasterized;
        _evictedBefore = _atlas.Evicted;
        _uploadedBytes = 0;
        _extraPasses = 0;
    }

    /// <summary>Gets whether a slot holds more staging memory than it keeps between frames.</summary>
    /// <param name="slot">The slot.</param>
    /// <returns><see langword="true"/> when <see cref="ReleaseStaging"/> should be called once the GPU has finished its frame.</returns>
    public bool HasStagingToRelease(int slot) => _staging[slot].Capacity > KeptStagingBytes;

    /// <summary>Releases the staging memory of a slot, if it holds more than it keeps. The GPU must have finished the frame of the slot.</summary>
    /// <param name="slot">The slot.</param>
    public void ReleaseStaging(int slot)
    {
        if (!HasStagingToRelease(slot))
            return;

        ReleaseRetired(slot);
        _staging[slot].Buffer->Release();
        _staging[slot] = default;
    }

    /// <summary>
    /// Writes the quads of the glyphs of some Glyph Runs into a slot, from where the pass before stopped and as far as
    /// the atlas has room, and records the upload of glyphs new to the atlas.
    /// </summary>
    /// <param name="list">The command list, open for recording, before the draws of the pass.</param>
    /// <param name="slot">The slot the frame was begun in.</param>
    /// <param name="runs">The Glyph Runs to draw, back to front, the same in every pass of a frame.</param>
    /// <param name="glyphs">The glyphs the runs index into.</param>
    /// <param name="cursor">Where the pass begins, which is the default for the first pass, and is moved to where the next one begins.</param>
    /// <returns>
    /// <see langword="true"/> when every run is prepared. Otherwise the run at <see cref="GlyphCursor.Run"/> is prepared in
    /// part and those before it whole, and their draws must be recorded before the next call.
    /// </returns>
    /// <exception cref="COMException">Direct3D 12 or DirectWrite failed.</exception>
    public bool Prepare(ID3D12GraphicsCommandList* list, int slot, ReadOnlySpan<GlyphRun> runs, ReadOnlySpan<Glyph> glyphs, ref GlyphCursor cursor)
    {
        if (runs.IsEmpty)
            return true;

        // The buffers only grow before the first pass, since the draws of earlier passes read them.
        if (cursor == default)
        {
            if (glyphs.Length > _capacities[slot])
            {
                _buffers[slot]->Release();
                CreateInstanceBuffer(slot, Math.Max(glyphs.Length, _capacities[slot] * 2));
            }

            if (_runRanges[slot].Length < runs.Length * 2)
                _runRanges[slot] = new int[Math.Max(runs.Length * 2, _runRanges[slot].Length * 2)];
        }

        var instances = _mapped[slot];
        var ranges = _runRanges[slot];
        var count = cursor.Instances;
        for (var r = cursor.Run; r < runs.Length; r++)
        {
            var run = runs[r];
            var start = count;
            for (var i = r == cursor.Run ? cursor.Glyph : 0; i < run.Count; i++)
            {
                var glyph = glyphs[run.Start + i];

                // Glyphs snap to the pixel grid vertically and to a quarter of a pixel horizontally, as in Skia.
                var whole = MathF.Floor(glyph.X);
                var bin = (int)MathF.Floor(((glyph.X - whole) * GlyphAtlas.SubpixelBins) + 0.5f);
                if (bin == GlyphAtlas.SubpixelBins)
                {
                    whole++;
                    bin = 0;
                }

                if (!_atlas.TryGet(run.Face, run.Size, glyph.Id, bin, out var image))
                {
                    ranges[r * 2] = start;
                    ranges[(r * 2) + 1] = count - start;
                    cursor = new GlyphCursor(r, i, count);
                    _extraPasses++;
                    EndPass(list, slot);

                    return false;
                }

                if (image.Width == 0)
                    continue;

                var baseline = MathF.Floor(glyph.Y + 0.5f);
                var left = (image.Page * PageStride) + image.X;
                instances[count++] = new GlyphInstance(
                    new Rect(whole + image.Left, baseline + image.Top, image.Width, image.Height),
                    new Rect(left, image.Y, left + image.Width, image.Y + image.Height),
                    run.Color,
                    (uint)run.ClipIndex);
            }

            ranges[r * 2] = start;
            ranges[(r * 2) + 1] = count - start;
        }

        EndPass(list, slot);

        return true;
    }

    /// <summary>Records consecutive Glyph Runs of those last prepared into a slot as one draw call, over what the render target already holds.</summary>
    /// <param name="list">The command list, open for recording.</param>
    /// <param name="srgbTarget">The <c>_SRGB</c> render target view, in the render target state.</param>
    /// <param name="size">The size of the render target, in physical pixels.</param>
    /// <param name="scissor">The pixels that may be drawn.</param>
    /// <param name="slot">The slot <see cref="Prepare"/> filled.</param>
    /// <param name="firstRun">The index of the first Glyph Run among those prepared.</param>
    /// <param name="runCount">The number of Glyph Runs, with no quad drawn between them.</param>
    public void Draw(ID3D12GraphicsCommandList* list, D3D12_CPU_DESCRIPTOR_HANDLE srgbTarget, PixelSize size, RECT scissor, int slot, int firstRun, int runCount)
    {
        var ranges = _runRanges[slot];
        var last = firstRun + runCount - 1;
        var start = ranges[firstRun * 2];
        var count = ranges[last * 2] + ranges[(last * 2) + 1] - start;
        if (count == 0)
            return;

        list->OMSetRenderTargets(1, &srgbTarget, false, null);
        var viewport = new D3D12_VIEWPORT { Width = size.Width, Height = size.Height, MaxDepth = 1 };
        list->RSSetViewports(1, &viewport);
        list->RSSetScissorRects(1, &scissor);

        list->SetPipelineState(ClipAddress != 0 ? ClippedPipeline() : _pipeline);
        list->SetGraphicsRootSignature(_rootSignature);
        var heap = _srvHeap;
        list->SetDescriptorHeaps(1, &heap);
        var constants = stackalloc float[2] { size.Width, size.Height };
        list->SetGraphicsRoot32BitConstants(0, 2, constants, 0);
        list->SetGraphicsRootDescriptorTable(1, _srvHeap->GetGPUDescriptorHandleForHeapStart());
        if (ClipAddress != 0)
            list->SetGraphicsRootShaderResourceView(2, ClipAddress);

        list->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLESTRIP);
        var view = new D3D12_VERTEX_BUFFER_VIEW
        {
            BufferLocation = _buffers[slot]->GetGPUVirtualAddress(),
            SizeInBytes = (uint)(_capacities[slot] * sizeof(GlyphInstance)),
            StrideInBytes = (uint)sizeof(GlyphInstance),
        };
        list->IASetVertexBuffers(0, 1, &view);
        list->DrawInstanced(4, (uint)count, 0, (uint)start);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var buffer in _buffers)
            buffer->Release();

        for (var slot = 0; slot < _staging.Length; slot++)
        {
            ReleaseRetired(slot);
            if (_staging[slot].Buffer != null)
                _staging[slot].Buffer->Release();
        }

        _atlas.Dispose();
        foreach (var page in _pages)
        {
            if (page.Texture != null)
                page.Texture->Release();
        }

        _srvHeap->Release();
        if (_clippedPipeline != null)
            _clippedPipeline->Release();

        _pipeline->Release();
        _rootSignature->Release();
    }

    /// <summary>Records the upload of the glyphs a pass added to the atlas, and ends the pass.</summary>
    /// <param name="list">The command list, open for recording.</param>
    /// <param name="slot">The slot the frame was begun in.</param>
    private void EndPass(ID3D12GraphicsCommandList* list, int slot)
    {
        var bytes = 0L;
        for (var i = 0; i < _atlas.PageCount; i++)
        {
            if (_pages[i].Texture == null)
                CreatePage(i);

            var page = _atlas.GetPage(i);
            foreach (var row in page.DirtyRows)
                bytes += StagedBytes(page, row);
        }

        if (bytes > 0)
        {
            // Room for the whole pass is taken at once, so the staging buffer is replaced at most once a pass.
            var offset = Reserve(slot, bytes);
            for (var i = 0; i < _atlas.PageCount; i++)
            {
                var page = _atlas.GetPage(i);
                if (page.DirtyRows.IsEmpty)
                    continue;

                var resources = _pages[i];
                Transition(list, resources.Texture, D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE, D3D12_RESOURCE_STATE_COPY_DEST);
                foreach (var row in page.DirtyRows)
                {
                    RecordCopy(list, slot, offset, page, row, resources);
                    offset += StagedBytes(page, row);
                }

                Transition(list, resources.Texture, D3D12_RESOURCE_STATE_COPY_DEST, D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);
                page.ClearDirty();
            }
        }

        _atlas.EndPass();
    }

    /// <summary>Gets the room the part of a row written since the last upload takes in a staging buffer.</summary>
    /// <param name="page">The page.</param>
    /// <param name="row">The row.</param>
    /// <returns>The bytes, a multiple of the alignment of a texture copy.</returns>
    private static long StagedBytes(AtlasPage page, AtlasRow row) =>
        Align(RowPitch(page, row) * row.Height, TerraFX.Interop.DirectX.D3D12.D3D12_TEXTURE_DATA_PLACEMENT_ALIGNMENT);

    /// <summary>Gets the distance between two lines of the written part of a row in a staging buffer.</summary>
    /// <param name="page">The page.</param>
    /// <param name="row">The row.</param>
    /// <returns>The bytes.</returns>
    private static long RowPitch(AtlasPage page, AtlasRow row) =>
        Align((long)(row.PenX - row.DirtyLeft) * page.BytesPerPixel, TerraFX.Interop.DirectX.D3D12.D3D12_TEXTURE_DATA_PITCH_ALIGNMENT);

    /// <summary>Copies the part of a row written since the last upload into the slot's staging buffer, and records its copy into the texture.</summary>
    /// <param name="list">The command list, open for recording.</param>
    /// <param name="slot">The slot.</param>
    /// <param name="offset">The offset of the room taken for the row in the staging buffer.</param>
    /// <param name="page">The page.</param>
    /// <param name="row">The row.</param>
    /// <param name="resources">The texture of the page, in the copy destination state.</param>
    private void RecordCopy(ID3D12GraphicsCommandList* list, int slot, long offset, AtlasPage page, AtlasRow row, in PageResources resources)
    {
        var width = row.PenX - row.DirtyLeft;
        var rowBytes = width * page.BytesPerPixel;
        var rowPitch = RowPitch(page, row);

        var target = _staging[slot].Mapped + offset;
        var pixels = page.Pixels + ((((long)row.Top * page.Size) + row.DirtyLeft) * page.BytesPerPixel);
        for (var line = 0; line < row.Height; line++)
            new ReadOnlySpan<byte>(pixels + ((long)line * page.Size * page.BytesPerPixel), rowBytes).CopyTo(new Span<byte>(target + ((long)line * rowPitch), rowBytes));

        var source = new D3D12_TEXTURE_COPY_LOCATION { pResource = _staging[slot].Buffer, Type = D3D12_TEXTURE_COPY_TYPE_PLACED_FOOTPRINT };
        source.PlacedFootprint = new D3D12_PLACED_SUBRESOURCE_FOOTPRINT
        {
            Offset = (ulong)offset,
            Footprint = new D3D12_SUBRESOURCE_FOOTPRINT
            {
                Format = resources.Format,
                Width = (uint)width,
                Height = (uint)row.Height,
                Depth = 1,
                RowPitch = (uint)rowPitch,
            },
        };
        var destination = new D3D12_TEXTURE_COPY_LOCATION { pResource = resources.Texture, Type = D3D12_TEXTURE_COPY_TYPE_SUBRESOURCE_INDEX };
        destination.SubresourceIndex = 0;
        list->CopyTextureRegion(&destination, (uint)row.DirtyLeft, (uint)row.Top, 0, &source, null);
        _uploadedBytes += (long)rowBytes * row.Height;
    }

    /// <summary>Takes room in a slot's staging buffer, replacing the buffer by a larger one when it has too little left.</summary>
    /// <param name="slot">The slot.</param>
    /// <param name="bytes">The room, in bytes.</param>
    /// <returns>The offset of the room in the buffer, aligned for a texture copy.</returns>
    private long Reserve(int slot, long bytes)
    {
        ref var staging = ref _staging[slot];
        var offset = Align(staging.Used, TerraFX.Interop.DirectX.D3D12.D3D12_TEXTURE_DATA_PLACEMENT_ALIGNMENT);
        if (offset + bytes > staging.Capacity)
        {
            var capacity = Math.Max(bytes, Math.Max(staging.Capacity * 2, SmallestStagingBytes));
            var buffer = CreateUploadBuffer((ulong)capacity, out var mapped);

            // Copies the frame has recorded read the old buffer, so then it lives until the frame has finished.
            if (staging.Used > 0)
                _retired[slot].Add((nint)staging.Buffer);
            else if (staging.Buffer != null)
                staging.Buffer->Release();

            staging = new Staging { Buffer = buffer, Mapped = (byte*)mapped, Capacity = capacity };
            offset = 0;
        }

        staging.Used = offset + bytes;

        return offset;
    }

    /// <summary>Releases the staging buffers a slot has replaced. The GPU must have finished the frame of the slot.</summary>
    /// <param name="slot">The slot.</param>
    private void ReleaseRetired(int slot)
    {
        foreach (var buffer in _retired[slot])
            ((ID3D12Resource*)buffer)->Release();

        _retired[slot].Clear();
    }

    /// <summary>Rounds a number up to a multiple of a power of two.</summary>
    /// <param name="value">The number.</param>
    /// <param name="alignment">The power of two.</param>
    /// <returns>The multiple.</returns>
    private static long Align(long value, long alignment) => (value + alignment - 1) & ~(alignment - 1);

    /// <summary>Records a state transition of a page texture.</summary>
    /// <param name="list">The command list, open for recording.</param>
    /// <param name="texture">The texture.</param>
    /// <param name="before">The state it is in.</param>
    /// <param name="after">The state it moves to.</param>
    private static void Transition(ID3D12GraphicsCommandList* list, ID3D12Resource* texture, D3D12_RESOURCE_STATES before, D3D12_RESOURCE_STATES after)
    {
        var barrier = D3D12_RESOURCE_BARRIER.InitTransition(texture, before, after);
        list->ResourceBarrier(1, &barrier);
    }

    /// <summary>Creates the texture and the view of an atlas page.</summary>
    /// <param name="index">The index of the page, whose descriptor no draw recorded so far reads.</param>
    private void CreatePage(int index)
    {
        var page = _atlas.GetPage(index);
        var format = page.BytesPerPixel == 1 ? DXGI_FORMAT_R8_UNORM : DXGI_FORMAT_B8G8R8A8_UNORM;
        var desc = new D3D12_RESOURCE_DESC
        {
            Dimension = D3D12_RESOURCE_DIMENSION_TEXTURE2D,
            Width = (ulong)page.Size,
            Height = (uint)page.Size,
            DepthOrArraySize = 1,
            MipLevels = 1,
            Format = format,
            SampleDesc = new DXGI_SAMPLE_DESC(1, 0),
            Layout = D3D12_TEXTURE_LAYOUT_UNKNOWN,
        };
        var defaultHeap = new D3D12_HEAP_PROPERTIES { Type = D3D12_HEAP_TYPE_DEFAULT };
        ID3D12Resource* texture;

        // The shader's ternary reads every color page, so draws recorded before this page was added read it too once its
        // descriptor is written. It must therefore be readable from the start, not only after its first upload.
        Direct3D12Surface.ThrowIfFailed(_device->CreateCommittedResource(&defaultHeap, D3D12_HEAP_FLAG_NONE, &desc,
            D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE, null, __uuidof<ID3D12Resource>(), (void**)&texture));
        _device->CreateShaderResourceView(texture, null, PageDescriptor(index));
        _pages[index] = new PageResources { Texture = texture, Format = format };
    }

    /// <summary>Gets the place of the descriptor of an atlas page.</summary>
    /// <param name="index">The index of the page.</param>
    /// <returns>The descriptor handle.</returns>
    private D3D12_CPU_DESCRIPTOR_HANDLE PageDescriptor(int index)
    {
        var handle = _srvHeap->GetCPUDescriptorHandleForHeapStart();
        handle.ptr += (nuint)index * _device->GetDescriptorHandleIncrementSize(D3D12_DESCRIPTOR_HEAP_TYPE_CBV_SRV_UAV);

        return handle;
    }

    /// <summary>Creates and maps the instance upload buffer of a slot.</summary>
    /// <param name="slot">The slot.</param>
    /// <param name="capacity">The number of glyph quads the buffer holds.</param>
    private void CreateInstanceBuffer(int slot, int capacity)
    {
        _buffers[slot] = CreateUploadBuffer((ulong)(capacity * sizeof(GlyphInstance)), out var mapped);
        _mapped[slot] = (GlyphInstance*)mapped;
        _capacities[slot] = capacity;
    }

    /// <summary>Creates an upload buffer and maps it for the whole of its life.</summary>
    /// <param name="bytes">The size of the buffer, in bytes.</param>
    /// <param name="mapped">The mapped memory.</param>
    /// <returns>The buffer.</returns>
    private ID3D12Resource* CreateUploadBuffer(ulong bytes, out void* mapped)
    {
        var desc = new D3D12_RESOURCE_DESC
        {
            Dimension = D3D12_RESOURCE_DIMENSION_BUFFER,
            Width = bytes,
            Height = 1,
            DepthOrArraySize = 1,
            MipLevels = 1,
            SampleDesc = new DXGI_SAMPLE_DESC(1, 0),
            Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR,
        };
        var heap = new D3D12_HEAP_PROPERTIES { Type = D3D12_HEAP_TYPE_UPLOAD };
        ID3D12Resource* buffer;
        Direct3D12Surface.ThrowIfFailed(_device->CreateCommittedResource(&heap, D3D12_HEAP_FLAG_NONE, &desc,
            D3D12_RESOURCE_STATE_GENERIC_READ, null, __uuidof<ID3D12Resource>(), (void**)&buffer));

        void* pointer;
        var nothingRead = new D3D12_RANGE();
        Direct3D12Surface.ThrowIfFailed(buffer->Map(0, &nothingRead, &pointer));
        mapped = pointer;

        return buffer;
    }

    /// <summary>Creates the root signature: the viewport size for the vertex shader, and the atlas for the pixel shader.</summary>
    /// <returns>The root signature.</returns>
    private ID3D12RootSignature* CreateRootSignature()
    {
        var range = new D3D12_DESCRIPTOR_RANGE
        {
            RangeType = D3D12_DESCRIPTOR_RANGE_TYPE_SRV,
            NumDescriptors = PageSlots,
            BaseShaderRegister = 0,
        };
        var parameters = stackalloc D3D12_ROOT_PARAMETER[3];
        parameters[0] = new D3D12_ROOT_PARAMETER
        {
            ParameterType = D3D12_ROOT_PARAMETER_TYPE_32BIT_CONSTANTS,
            ShaderVisibility = D3D12_SHADER_VISIBILITY_VERTEX,
        };
        parameters[0].Constants = new D3D12_ROOT_CONSTANTS { ShaderRegister = 0, Num32BitValues = 2 };
        parameters[1] = new D3D12_ROOT_PARAMETER
        {
            ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE,
            ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL,
        };
        parameters[1].DescriptorTable = new D3D12_ROOT_DESCRIPTOR_TABLE { NumDescriptorRanges = 1, pDescriptorRanges = &range };
        parameters[2] = QuadRenderer.ClipParameter();
        var desc = new D3D12_ROOT_SIGNATURE_DESC
        {
            NumParameters = 3,
            pParameters = parameters,
            Flags = D3D12_ROOT_SIGNATURE_FLAG_ALLOW_INPUT_ASSEMBLER_INPUT_LAYOUT,
        };

        ID3DBlob* blob;
        ID3DBlob* error = null;
        var result = D3D12SerializeRootSignature(&desc, D3D_ROOT_SIGNATURE_VERSION_1, &blob, &error);
        if (error != null)
            error->Release();

        Direct3D12Surface.ThrowIfFailed(result);

        try
        {
            ID3D12RootSignature* signature;
            Direct3D12Surface.ThrowIfFailed(_device->CreateRootSignature(0, blob->GetBufferPointer(), blob->GetBufferSize(),
                __uuidof<ID3D12RootSignature>(), (void**)&signature));

            return signature;
        }
        finally
        {
            blob->Release();
        }
    }

    /// <summary>Gets the pipeline of frames with clips, creating it the first time.</summary>
    /// <returns>The pipeline.</returns>
    private ID3D12PipelineState* ClippedPipeline()
    {
        if (_clippedPipeline == null)
            _clippedPipeline = CreatePipeline(_targetFormat, _clippedPixelShader);

        return _clippedPipeline;
    }

    /// <summary>Creates the pipeline that draws glyph quads with straight-alpha blending in linear light.</summary>
    /// <param name="srgbFormat">The <c>_SRGB</c> format of the render target views.</param>
    /// <param name="pixel">The pixel shader.</param>
    /// <returns>The pipeline.</returns>
    private ID3D12PipelineState* CreatePipeline(DXGI_FORMAT srgbFormat, CompiledShader pixel)
    {
        fixed (byte* vertexShader = _vertexShader.Bytecode)
        fixed (byte* pixelShader = pixel.Bytecode)
        {
            fixed (byte* rect = "RECT"u8)
            fixed (byte* uv = "UV"u8)
            fixed (byte* color = "COLOR"u8)
            fixed (byte* clip = "CLIP"u8)
            {
                var elements = stackalloc D3D12_INPUT_ELEMENT_DESC[4];
                elements[0] = QuadRenderer.Element(rect, DXGI_FORMAT_R32G32B32A32_FLOAT, 0);
                elements[1] = QuadRenderer.Element(uv, DXGI_FORMAT_R32G32B32A32_FLOAT, 16);
                elements[2] = QuadRenderer.Element(color, DXGI_FORMAT_R32G32B32A32_FLOAT, 32);
                elements[3] = QuadRenderer.Element(clip, DXGI_FORMAT_R32_UINT, 48);

                var desc = new D3D12_GRAPHICS_PIPELINE_STATE_DESC
                {
                    pRootSignature = _rootSignature,
                    VS = new D3D12_SHADER_BYTECODE { pShaderBytecode = vertexShader, BytecodeLength = (nuint)_vertexShader.Bytecode.Length },
                    PS = new D3D12_SHADER_BYTECODE { pShaderBytecode = pixelShader, BytecodeLength = (nuint)pixel.Bytecode.Length },
                    SampleMask = uint.MaxValue,
                    PrimitiveTopologyType = D3D12_PRIMITIVE_TOPOLOGY_TYPE_TRIANGLE,
                    NumRenderTargets = 1,
                    SampleDesc = new DXGI_SAMPLE_DESC(1, 0),
                    InputLayout = new D3D12_INPUT_LAYOUT_DESC { pInputElementDescs = elements, NumElements = 4 },
                };
                desc.RTVFormats[0] = srgbFormat;
                desc.RasterizerState.FillMode = D3D12_FILL_MODE_SOLID;
                desc.RasterizerState.CullMode = D3D12_CULL_MODE_NONE;
                desc.RasterizerState.DepthClipEnable = true;
                desc.BlendState.RenderTarget[0] = new D3D12_RENDER_TARGET_BLEND_DESC
                {
                    BlendEnable = true,
                    SrcBlend = D3D12_BLEND_SRC_ALPHA,
                    DestBlend = D3D12_BLEND_INV_SRC_ALPHA,
                    BlendOp = D3D12_BLEND_OP_ADD,
                    SrcBlendAlpha = D3D12_BLEND_ONE,
                    DestBlendAlpha = D3D12_BLEND_INV_SRC_ALPHA,
                    BlendOpAlpha = D3D12_BLEND_OP_ADD,
                    LogicOp = D3D12_LOGIC_OP_NOOP,
                    RenderTargetWriteMask = (byte)D3D12_COLOR_WRITE_ENABLE.D3D12_COLOR_WRITE_ENABLE_ALL,
                };

                ID3D12PipelineState* pipeline;
                Direct3D12Surface.ThrowIfFailed(_device->CreateGraphicsPipelineState(&desc, __uuidof<ID3D12PipelineState>(), (void**)&pipeline));

                return pipeline;
            }
        }
    }

    /// <summary>The GPU objects of one atlas page.</summary>
    private struct PageResources
    {
        /// <summary>The texture the shader reads, or <see langword="null"/> before the page was added.</summary>
        public ID3D12Resource* Texture;

        /// <summary>The format of the texture.</summary>
        public DXGI_FORMAT Format;
    }

    /// <summary>The staging buffer of one slot.</summary>
    private struct Staging
    {
        /// <summary>The upload buffer, or <see langword="null"/> before the slot first uploaded.</summary>
        public ID3D12Resource* Buffer;

        /// <summary>The mapped memory of the buffer.</summary>
        public byte* Mapped;

        /// <summary>The size of the buffer, in bytes.</summary>
        public long Capacity;

        /// <summary>The bytes the frame of the slot has used.</summary>
        public long Used;
    }

    /// <summary>One glyph quad as the vertex shader reads it.</summary>
    /// <param name="Bounds">The rectangle the glyph covers, in whole physical pixels.</param>
    /// <param name="Atlas">The left, top, right and bottom of the glyph in its page, in texels, with <see cref="PageStride"/> times the page added across.</param>
    /// <param name="Color">The text color, gamma-encoded.</param>
    /// <param name="Clip">The index of the clip the glyph is drawn within.</param>
    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct GlyphInstance(Rect Bounds, Rect Atlas, Color Color, uint Clip);
}
