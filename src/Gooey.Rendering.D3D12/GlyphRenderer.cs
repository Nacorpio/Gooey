using System.Runtime.InteropServices;
using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;
using static TerraFX.Interop.DirectX.D3D_PRIMITIVE_TOPOLOGY;
using static TerraFX.Interop.DirectX.D3D_ROOT_SIGNATURE_VERSION;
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
/// <see cref="Prepare"/> turns every glyph of the packet into a quad in the slot's persistently mapped upload buffer
/// and records the upload of new atlas rows; <see cref="Draw"/> then draws one run. A frame allocates nothing once its
/// glyphs are in the atlas and the buffers are large enough. A surface uses one slot per frame in flight and must only
/// prepare a slot whose previous frame the GPU has finished.
/// </para>
/// </remarks>
internal sealed unsafe class GlyphRenderer : IDisposable
{
    /// <summary>The number of glyph quads an upload buffer holds before it first grows.</summary>
    private const int InitialCapacity = 1024;

    /// <summary>
    /// The shader. Each quad covers whole pixels and reads the atlas one texel per pixel, since the subpixel offset is
    /// already in the rasterized glyph. Coverage gets the enhanced contrast curve of Direct2D, at 0.5, so stems that
    /// blending in linear light makes lighter keep the weight Skia gives them.
    /// </summary>
    private static ReadOnlySpan<byte> ShaderSource => """
        cbuffer Constants : register(b0) { float2 Viewport; };
        Texture2D<float> Atlas : register(t0);
        static const float EnhancedContrast = 0.5;
        struct VertexInput { float4 rect : RECT; float4 uv : UV; float4 color : COLOR; uint vertex : SV_VertexID; };
        struct PixelInput { float4 position : SV_Position; float2 uv : UV; nointerpolation float4 color : COLOR; };
        float3 ToLinear(float3 c)
        {
            float3 magnitude = abs(c);
            return sign(c) * (magnitude <= 0.04045 ? magnitude / 12.92 : pow((magnitude + 0.055) / 1.055, 2.4));
        }
        PixelInput vs(VertexInput input)
        {
            float2 corner = float2(input.vertex & 1, input.vertex >> 1);
            float2 position = input.rect.xy + corner * input.rect.zw;
            PixelInput output;
            output.position = float4(position / Viewport * float2(2, -2) + float2(-1, 1), 0, 1);
            output.uv = lerp(input.uv.xy, input.uv.zw, corner);
            output.color = float4(ToLinear(input.color.rgb), input.color.a);
            return output;
        }
        float4 ps(PixelInput input) : SV_Target
        {
            float coverage = Atlas.Load(int3(input.uv, 0));
            coverage = coverage * (EnhancedContrast + 1) / (coverage * EnhancedContrast + 1);
            return float4(input.color.rgb, input.color.a * coverage);
        }
        """u8;

    /// <summary>The device that owns every object.</summary>
    private readonly ID3D12Device* _device;

    /// <summary>The root signature: the viewport size as root constants, and the atlas as a descriptor table.</summary>
    private readonly ID3D12RootSignature* _rootSignature;

    /// <summary>The pipeline that draws glyph quads with straight-alpha blending into an sRGB view.</summary>
    private readonly ID3D12PipelineState* _pipeline;

    /// <summary>The shader-visible heap that holds the atlas's shader resource view.</summary>
    private readonly ID3D12DescriptorHeap* _srvHeap;

    /// <summary>The atlas texture the shader reads.</summary>
    private readonly ID3D12Resource* _atlasTexture;

    /// <summary>The upload buffer the atlas rasterizes into, and new rows are copied from.</summary>
    private readonly ID3D12Resource* _atlasUpload;

    /// <summary>The atlas, which writes into <see cref="_atlasUpload"/>.</summary>
    private readonly GlyphAtlas _atlas;

    /// <summary>The instance upload buffer of each slot.</summary>
    private readonly ID3D12Resource*[] _buffers;

    /// <summary>The mapped memory of each slot's instance upload buffer.</summary>
    private readonly GlyphInstance*[] _mapped;

    /// <summary>The number of glyph quads each slot's upload buffer holds.</summary>
    private readonly int[] _capacities;

    /// <summary>For each slot, the first quad of each Glyph Run followed by the run's number of quads.</summary>
    private readonly int[][] _runRanges;

    /// <summary>Whether the atlas texture is in the pixel shader resource state, rather than the copy destination state.</summary>
    private bool _atlasReadable;

    /// <summary>The bytecode of the vertex shader, compiled once per process; a failed compile is tried again by the next renderer.</summary>
    private static readonly Lazy<byte[]> _vertexShader = new(static () => QuadRenderer.Compile(ShaderSource, "vs"u8, "vs_5_0"u8), LazyThreadSafetyMode.PublicationOnly);

    /// <summary>The bytecode of the pixel shader, compiled once per process; a failed compile is tried again by the next renderer.</summary>
    private static readonly Lazy<byte[]> _pixelShader = new(static () => QuadRenderer.Compile(ShaderSource, "ps"u8, "ps_5_0"u8), LazyThreadSafetyMode.PublicationOnly);

    /// <summary>Creates a glyph renderer with an empty atlas, ready to draw into any slot.</summary>
    /// <param name="device">The device that creates and owns every GPU object of the renderer.</param>
    /// <param name="srgbFormat">The <c>_SRGB</c> format of the render target views glyphs are drawn into.</param>
    /// <param name="slotCount">The number of frames that may be in flight at once.</param>
    /// <exception cref="COMException">Direct3D 12 or DirectWrite failed.</exception>
    /// <exception cref="InvalidOperationException">The shader did not compile.</exception>
    public GlyphRenderer(ID3D12Device* device, DXGI_FORMAT srgbFormat, int slotCount)
    {
        // The input layout reads GlyphInstance's fields at fixed offsets, so a change to Rect or Color must fail loudly here.
        if (sizeof(GlyphInstance) != 48)
            throw new InvalidOperationException($"A glyph instance is {sizeof(GlyphInstance)} bytes, but the glyph input layout expects 48.");

        _device = device;
        _rootSignature = CreateRootSignature();
        _pipeline = CreatePipeline(srgbFormat);

        var heapDesc = new D3D12_DESCRIPTOR_HEAP_DESC
        {
            Type = D3D12_DESCRIPTOR_HEAP_TYPE_CBV_SRV_UAV,
            NumDescriptors = 1,
            Flags = D3D12_DESCRIPTOR_HEAP_FLAG_SHADER_VISIBLE,
        };
        ID3D12DescriptorHeap* srvHeap;
        Direct3D12Surface.ThrowIfFailed(_device->CreateDescriptorHeap(&heapDesc, __uuidof<ID3D12DescriptorHeap>(), (void**)&srvHeap));
        _srvHeap = srvHeap;

        var textureDesc = new D3D12_RESOURCE_DESC
        {
            Dimension = D3D12_RESOURCE_DIMENSION_TEXTURE2D,
            Width = GlyphAtlas.Size,
            Height = GlyphAtlas.Size,
            DepthOrArraySize = 1,
            MipLevels = 1,
            Format = DXGI_FORMAT_R8_UNORM,
            SampleDesc = new DXGI_SAMPLE_DESC(1, 0),
            Layout = D3D12_TEXTURE_LAYOUT_UNKNOWN,
        };
        var defaultHeap = new D3D12_HEAP_PROPERTIES { Type = D3D12_HEAP_TYPE_DEFAULT };
        ID3D12Resource* texture;
        Direct3D12Surface.ThrowIfFailed(_device->CreateCommittedResource(&defaultHeap, D3D12_HEAP_FLAG_NONE, &textureDesc,
            D3D12_RESOURCE_STATE_COPY_DEST, null, __uuidof<ID3D12Resource>(), (void**)&texture));
        _atlasTexture = texture;
        _device->CreateShaderResourceView(texture, null, srvHeap->GetCPUDescriptorHandleForHeapStart());

        _atlasUpload = CreateUploadBuffer((ulong)GlyphAtlas.Size * GlyphAtlas.Size, out var atlasPixels);
        NativeMemory.Clear(atlasPixels, (nuint)GlyphAtlas.Size * GlyphAtlas.Size);
        _atlas = new GlyphAtlas((byte*)atlasPixels);

        _buffers = new ID3D12Resource*[slotCount];
        _mapped = new GlyphInstance*[slotCount];
        _capacities = new int[slotCount];
        _runRanges = new int[slotCount][];
        for (var slot = 0; slot < slotCount; slot++)
        {
            CreateInstanceBuffer(slot, InitialCapacity);
            _runRanges[slot] = new int[32];
        }
    }

    /// <summary>Compiles the shaders once per process, if no earlier call did, so creating a renderer later skips that work.</summary>
    /// <exception cref="InvalidOperationException">A shader did not compile.</exception>
    internal static void CompileShaders()
    {
        _ = _vertexShader.Value;
        _ = _pixelShader.Value;
    }

    /// <summary>Writes the quad of every glyph of a packet into a slot, and records the upload of glyphs new to the atlas.</summary>
    /// <param name="list">The command list, open for recording, before any draw that reads the atlas.</param>
    /// <param name="slot">The slot whose upload buffer the GPU has finished reading.</param>
    /// <param name="packet">The frame.</param>
    /// <exception cref="InvalidOperationException">The atlas has no room left for a new glyph.</exception>
    public void Prepare(ID3D12GraphicsCommandList* list, int slot, in FramePacket packet)
    {
        var runs = packet.GlyphRuns.Span;
        var glyphs = packet.Glyphs.Span;
        if (runs.IsEmpty)
            return;

        if (glyphs.Length > _capacities[slot])
        {
            _buffers[slot]->Release();
            CreateInstanceBuffer(slot, Math.Max(glyphs.Length, _capacities[slot] * 2));
        }

        if (_runRanges[slot].Length < runs.Length * 2)
            _runRanges[slot] = new int[Math.Max(runs.Length * 2, _runRanges[slot].Length * 2)];

        var instances = _mapped[slot];
        var ranges = _runRanges[slot];
        var count = 0;
        for (var r = 0; r < runs.Length; r++)
        {
            var run = runs[r];
            var start = count;
            foreach (var glyph in glyphs.Slice(run.Start, run.Count))
            {
                // Glyphs snap to the pixel grid vertically and to a quarter of a pixel horizontally, as in Skia.
                var whole = MathF.Floor(glyph.X);
                var bin = (int)MathF.Floor(((glyph.X - whole) * GlyphAtlas.SubpixelBins) + 0.5f);
                if (bin == GlyphAtlas.SubpixelBins)
                {
                    whole++;
                    bin = 0;
                }

                var image = _atlas.Get(run.Face, run.Size, glyph.Id, bin);
                if (image.Width == 0)
                    continue;

                var baseline = MathF.Floor(glyph.Y + 0.5f);
                instances[count++] = new GlyphInstance(
                    new Rect(whole + image.Left, baseline + image.Top, image.Width, image.Height),
                    new Rect(image.X, image.Y, image.X + image.Width, image.Y + image.Height),
                    run.Color);
            }

            ranges[r * 2] = start;
            ranges[(r * 2) + 1] = count - start;
        }

        if (_atlas.HasDirtyRows)
            RecordAtlasUpload(list);
    }

    /// <summary>Records consecutive Glyph Runs of the packet last prepared into a slot as one draw call, over what the render target already holds.</summary>
    /// <param name="list">The command list, open for recording.</param>
    /// <param name="srgbTarget">The <c>_SRGB</c> render target view, in the render target state.</param>
    /// <param name="size">The size of the render target, in physical pixels.</param>
    /// <param name="slot">The slot <see cref="Prepare"/> filled.</param>
    /// <param name="firstRun">The index of the first Glyph Run in the packet.</param>
    /// <param name="runCount">The number of Glyph Runs, with no quad drawn between them.</param>
    public void Draw(ID3D12GraphicsCommandList* list, D3D12_CPU_DESCRIPTOR_HANDLE srgbTarget, PixelSize size, int slot, int firstRun, int runCount)
    {
        var ranges = _runRanges[slot];
        var last = firstRun + runCount - 1;
        var start = ranges[firstRun * 2];
        var count = ranges[last * 2] + ranges[(last * 2) + 1] - start;
        if (count == 0)
            return;

        list->OMSetRenderTargets(1, &srgbTarget, false, null);
        var viewport = new D3D12_VIEWPORT { Width = size.Width, Height = size.Height, MaxDepth = 1 };
        var scissor = new RECT(0, 0, size.Width, size.Height);
        list->RSSetViewports(1, &viewport);
        list->RSSetScissorRects(1, &scissor);

        list->SetPipelineState(_pipeline);
        list->SetGraphicsRootSignature(_rootSignature);
        var heap = _srvHeap;
        list->SetDescriptorHeaps(1, &heap);
        var constants = stackalloc float[2] { size.Width, size.Height };
        list->SetGraphicsRoot32BitConstants(0, 2, constants, 0);
        list->SetGraphicsRootDescriptorTable(1, _srvHeap->GetGPUDescriptorHandleForHeapStart());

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

        _atlas.Dispose();
        _atlasUpload->Release();
        _atlasTexture->Release();
        _srvHeap->Release();
        _pipeline->Release();
        _rootSignature->Release();
    }

    /// <summary>Records the copy of the atlas rows written since the last upload into the atlas texture.</summary>
    /// <param name="list">The command list, open for recording.</param>
    private void RecordAtlasUpload(ID3D12GraphicsCommandList* list)
    {
        if (_atlasReadable)
            Transition(list, D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE, D3D12_RESOURCE_STATE_COPY_DEST);

        var top = _atlas.DirtyTop;
        var source = new D3D12_TEXTURE_COPY_LOCATION { pResource = _atlasUpload, Type = D3D12_TEXTURE_COPY_TYPE_PLACED_FOOTPRINT };
        source.PlacedFootprint = new D3D12_PLACED_SUBRESOURCE_FOOTPRINT
        {
            Offset = (ulong)top * GlyphAtlas.Size,
            Footprint = new D3D12_SUBRESOURCE_FOOTPRINT
            {
                Format = DXGI_FORMAT_R8_UNORM,
                Width = GlyphAtlas.Size,
                Height = (uint)(_atlas.DirtyBottom - top),
                Depth = 1,
                RowPitch = GlyphAtlas.Size,
            },
        };
        var destination = new D3D12_TEXTURE_COPY_LOCATION { pResource = _atlasTexture, Type = D3D12_TEXTURE_COPY_TYPE_SUBRESOURCE_INDEX };
        destination.SubresourceIndex = 0;
        list->CopyTextureRegion(&destination, 0, (uint)top, 0, &source, null);

        Transition(list, D3D12_RESOURCE_STATE_COPY_DEST, D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);
        _atlasReadable = true;
        _atlas.ClearDirtyRows();
    }

    /// <summary>Records a state transition of the atlas texture.</summary>
    /// <param name="list">The command list, open for recording.</param>
    /// <param name="before">The state it is in.</param>
    /// <param name="after">The state it moves to.</param>
    private void Transition(ID3D12GraphicsCommandList* list, D3D12_RESOURCE_STATES before, D3D12_RESOURCE_STATES after)
    {
        var barrier = D3D12_RESOURCE_BARRIER.InitTransition(_atlasTexture, before, after);
        list->ResourceBarrier(1, &barrier);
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
            NumDescriptors = 1,
            BaseShaderRegister = 0,
        };
        var parameters = stackalloc D3D12_ROOT_PARAMETER[2];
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
        var desc = new D3D12_ROOT_SIGNATURE_DESC
        {
            NumParameters = 2,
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

    /// <summary>Creates the pipeline that draws glyph quads with straight-alpha blending in linear light.</summary>
    /// <param name="srgbFormat">The <c>_SRGB</c> format of the render target views.</param>
    /// <returns>The pipeline.</returns>
    private ID3D12PipelineState* CreatePipeline(DXGI_FORMAT srgbFormat)
    {
        fixed (byte* vertexShader = _vertexShader.Value)
        fixed (byte* pixelShader = _pixelShader.Value)
        {
            fixed (byte* rect = "RECT"u8)
            fixed (byte* uv = "UV"u8)
            fixed (byte* color = "COLOR"u8)
            {
                var elements = stackalloc D3D12_INPUT_ELEMENT_DESC[3];
                elements[0] = QuadRenderer.Element(rect, DXGI_FORMAT_R32G32B32A32_FLOAT, 0);
                elements[1] = QuadRenderer.Element(uv, DXGI_FORMAT_R32G32B32A32_FLOAT, 16);
                elements[2] = QuadRenderer.Element(color, DXGI_FORMAT_R32G32B32A32_FLOAT, 32);

                var desc = new D3D12_GRAPHICS_PIPELINE_STATE_DESC
                {
                    pRootSignature = _rootSignature,
                    VS = new D3D12_SHADER_BYTECODE { pShaderBytecode = vertexShader, BytecodeLength = (nuint)_vertexShader.Value.Length },
                    PS = new D3D12_SHADER_BYTECODE { pShaderBytecode = pixelShader, BytecodeLength = (nuint)_pixelShader.Value.Length },
                    SampleMask = uint.MaxValue,
                    PrimitiveTopologyType = D3D12_PRIMITIVE_TOPOLOGY_TYPE_TRIANGLE,
                    NumRenderTargets = 1,
                    SampleDesc = new DXGI_SAMPLE_DESC(1, 0),
                    InputLayout = new D3D12_INPUT_LAYOUT_DESC { pInputElementDescs = elements, NumElements = 3 },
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

    /// <summary>One glyph quad as the vertex shader reads it.</summary>
    /// <param name="Bounds">The rectangle the glyph covers, in whole physical pixels.</param>
    /// <param name="Atlas">The left, top, right and bottom of the glyph in the atlas, in texels.</param>
    /// <param name="Color">The text color, gamma-encoded.</param>
    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct GlyphInstance(Rect Bounds, Rect Atlas, Color Color);
}
