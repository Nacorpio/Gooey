using System.Runtime.InteropServices;
using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;
using static TerraFX.Interop.DirectX.D3D_PRIMITIVE_TOPOLOGY;
using static TerraFX.Interop.DirectX.D3D_ROOT_SIGNATURE_VERSION;
using static TerraFX.Interop.DirectX.D3D12_BLEND;
using static TerraFX.Interop.DirectX.D3D12_BLEND_OP;
using static TerraFX.Interop.DirectX.D3D12_COMPARISON_FUNC;
using static TerraFX.Interop.DirectX.D3D12_CULL_MODE;
using static TerraFX.Interop.DirectX.D3D12_DESCRIPTOR_RANGE_TYPE;
using static TerraFX.Interop.DirectX.D3D12_FILL_MODE;
using static TerraFX.Interop.DirectX.D3D12_FILTER;
using static TerraFX.Interop.DirectX.D3D12_LOGIC_OP;
using static TerraFX.Interop.DirectX.D3D12_PRIMITIVE_TOPOLOGY_TYPE;
using static TerraFX.Interop.DirectX.D3D12_ROOT_PARAMETER_TYPE;
using static TerraFX.Interop.DirectX.D3D12_ROOT_SIGNATURE_FLAGS;
using static TerraFX.Interop.DirectX.D3D12_SHADER_VISIBILITY;
using static TerraFX.Interop.DirectX.D3D12_TEXTURE_ADDRESS_MODE;
using static TerraFX.Interop.DirectX.DirectX;
using static TerraFX.Interop.DirectX.DXGI_FORMAT;
using static TerraFX.Interop.Windows.Windows;

namespace Gooey.Rendering.D3D12;

/// <summary>Draws a frame's Image quads, each as one quad textured with its picture, blended in gamma sRGB (ADR-0002, ADR-0027).</summary>
/// <remarks>
/// <para>
/// The textures come from a <see cref="PictureTextureCache"/>. Their pixels have premultiplied alpha, so filtering
/// never mixes in the color of a transparent pixel. A picture drawn scaled down is read with trilinear filtering from
/// its smaller levels, and every other one from its first level alone.
/// </para>
/// <para>
/// A surface calls <see cref="BeginFrame"/> for every frame, <see cref="Prepare"/> with the Images it redraws, then
/// <see cref="Draw"/> for each stretch of them. Consecutive Images of one picture are drawn by one instanced call.
/// </para>
/// </remarks>
internal sealed unsafe class ImageRenderer : IDisposable
{
    /// <summary>The number of Images an instance buffer holds before it first grows.</summary>
    private const int InitialCapacity = 64;

    /// <summary>
    /// The shader. The quad and its rounded edge are those of <see cref="QuadRenderer"/>. The gradients that pick a level
    /// of the texture are zero unless the picture is scaled down, so only then are the smaller levels read.
    /// </summary>
    private const string Common = """
        cbuffer Constants : register(b0) { float2 Viewport; };
        Texture2D<float4> Pixels : register(t0);
        SamplerState Smooth : register(s0);
        struct VertexInput { float4 rect : RECT; float radius : RADIUS; float shrinks : SHRINKS; uint clip : CLIP; uint vertex : SV_VertexID; };
        struct PixelInput { float4 position : SV_Position; float2 local : LOCAL; float2 uv : UV; nointerpolation float2 halfSize : HALFSIZE;
            nointerpolation float radius : RADIUS; nointerpolation float shrinks : SHRINKS; nointerpolation uint clip : CLIP; };
        """;

    /// <summary>The code of the vertex shader, which has no use for the clips.</summary>
    private const string VertexCode = """
        PixelInput vs(VertexInput input)
        {
            float2 corner = float2(input.vertex & 1, input.vertex >> 1);
            float2 halfSize = input.rect.zw * 0.5;
            float2 local = (corner * 2 - 1) * (halfSize + 1);
            float2 position = input.rect.xy + halfSize + local;
            PixelInput output;
            output.position = float4(position / Viewport * float2(2, -2) + float2(-1, 1), 0, 1);
            output.local = local;
            output.uv = local / input.rect.zw + 0.5;
            output.halfSize = halfSize;
            output.radius = min(input.radius, min(halfSize.x, halfSize.y));
            output.shrinks = input.shrinks;
            output.clip = input.clip;
            return output;
        }
        """;

    /// <summary>The code of the pixel shader, which clips its pixels.</summary>
    private const string PixelCode = """
        float4 ps(PixelInput input) : SV_Target
        {
            float2 q = abs(input.local) - input.halfSize + input.radius;
            float distance = length(max(q, 0)) + min(max(q.x, q.y), 0) - input.radius;
            float coverage = saturate(0.5 - distance) * ClipCoverage(input.clip, input.position.xy);
            return Pixels.SampleGrad(Smooth, input.uv, ddx(input.uv) * input.shrinks, ddy(input.uv) * input.shrinks) * coverage;
        }
        """;

    /// <summary>Gets the source of the vertex shader.</summary>
    private static byte[] VertexSource { get; } = System.Text.Encoding.UTF8.GetBytes(Common + VertexCode);

    /// <summary>Gets the source of the pixel shader of frames without clips.</summary>
    private static byte[] PixelSource { get; } = ClipShader.Without(Common + PixelCode);

    /// <summary>Gets the source of the pixel shader of frames with clips, which clips its pixels.</summary>
    private static byte[] ClippedPixelSource { get; } = ClipShader.With(Common + PixelCode);

    /// <summary>The vertex shader, compiled once per process.</summary>
    private static readonly CompiledShader _vertexShader = new(static () => QuadRenderer.Compile(VertexSource, "vs"u8, "vs_5_0"u8));

    /// <summary>The pixel shader, compiled once per process.</summary>
    private static readonly CompiledShader _pixelShader = new(static () => QuadRenderer.Compile(PixelSource, "ps"u8, "ps_5_0"u8));

    /// <summary>The pixel shader of frames with clips, compiled when the first one needs it.</summary>
    private static readonly CompiledShader _clippedPixelShader = new(static () => QuadRenderer.Compile(ClippedPixelSource, "ps"u8, "ps_5_0"u8));

    /// <summary>The device that owns every object.</summary>
    private readonly ID3D12Device* _device;

    /// <summary>The root signature: the viewport size as root constants, a texture as a descriptor table, and the sampler.</summary>
    private readonly ID3D12RootSignature* _rootSignature;

    /// <summary>The pipeline that draws textured quads with premultiplied-alpha blending.</summary>
    private readonly ID3D12PipelineState* _pipeline;

    /// <summary>The pipeline of frames with clips, created when the first one needs it.</summary>
    private ID3D12PipelineState* _clippedPipeline;

    /// <summary>The format of the render target views the pipelines draw into.</summary>
    private readonly DXGI_FORMAT _targetFormat;

    /// <summary>The instance upload buffer of each slot.</summary>
    private readonly nint[] _buffers;

    /// <summary>The mapped memory of each slot's instance upload buffer.</summary>
    private readonly nint[] _mapped;

    /// <summary>The number of Images each slot's instance buffer holds.</summary>
    private readonly int[] _capacities;

    /// <summary>Creates an image renderer with no textures.</summary>
    /// <param name="device">The device that creates and owns every GPU object of the renderer.</param>
    /// <param name="format">The format of the render targets drawn into.</param>
    /// <param name="slotCount">The number of frames that may be in flight at once.</param>
    /// <exception cref="COMException">Direct3D 12 failed.</exception>
    /// <exception cref="InvalidOperationException">The shader did not compile.</exception>
    public ImageRenderer(ID3D12Device* device, DXGI_FORMAT format, int slotCount)
    {
        // The input layout reads ImageInstance's fields at fixed offsets, so a change to Rect must fail loudly here.
        if (sizeof(ImageInstance) != 28)
            throw new InvalidOperationException($"An image instance is {sizeof(ImageInstance)} bytes, but the image input layout expects 28.");

        _device = device;
        _rootSignature = CreateRootSignature();
        _targetFormat = format;
        _pipeline = CreatePipeline(format, _pixelShader);
        Textures = new PictureTextureCache(device, slotCount);

        _buffers = new nint[slotCount];
        _mapped = new nint[slotCount];
        _capacities = new int[slotCount];
        for (var slot = 0; slot < slotCount; slot++)
            CreateInstanceBuffer(slot, InitialCapacity);
    }

    /// <summary>Gets the textures of the pictures.</summary>
    public PictureTextureCache Textures { get; }

    /// <summary>Compiles the shaders once per process, if no earlier call did, so creating a renderer later skips that work.</summary>
    /// <exception cref="InvalidOperationException">A shader did not compile.</exception>
    internal static void CompileShaders()
    {
        _ = _vertexShader.Bytecode;
        _ = _pixelShader.Bytecode;
    }

    /// <summary>Starts a frame, as <see cref="PictureTextureCache.BeginFrame"/>, and makes room for its Images in a slot.</summary>
    /// <param name="slot">The slot whose upload buffers the GPU has finished reading.</param>
    /// <param name="images">Every Image quad of the frame.</param>
    /// <returns><see langword="true"/> when textures must be released before the frame is recorded.</returns>
    public bool BeginFrame(int slot, ReadOnlySpan<ImageQuad> images)
    {
        if (images.Length > _capacities[slot])
        {
            var capacity = Math.Max(images.Length, _capacities[slot] * 2);
            ((ID3D12Resource*)_buffers[slot])->Release();
            CreateInstanceBuffer(slot, capacity);
        }

        return Textures.BeginFrame(images);
    }

    /// <summary>Gets or sets the GPU address of the clips of the frame being drawn, which the pixel shader reads.</summary>
    public ulong ClipAddress { get; set; }

    /// <summary>Records the uploads the Images to draw need, and writes their quads into a slot.</summary>
    /// <param name="list">The command list, open for recording, before any draw that reads the textures.</param>
    /// <param name="slot">The slot <see cref="BeginFrame"/> sized.</param>
    /// <param name="images">The Image quads to draw, back to front.</param>
    public void Prepare(ID3D12GraphicsCommandList* list, int slot, ReadOnlySpan<ImageQuad> images)
    {
        Textures.Upload(list, slot, images);

        var instances = (ImageInstance*)_mapped[slot];
        for (var i = 0; i < images.Length; i++)
        {
            ref readonly var image = ref images[i];
            var size = image.Picture.Size;
            var shrinks = image.Bounds.Width < size.Width || image.Bounds.Height < size.Height;
            instances[i] = new ImageInstance(image.Bounds, image.CornerRadius, shrinks ? 1f : 0f, (uint)image.ClipIndex);
        }
    }

    /// <summary>Records consecutive Image quads of those last prepared into a slot, over what the render target already holds.</summary>
    /// <param name="list">The command list, open for recording.</param>
    /// <param name="target">The render target view, in the render target state.</param>
    /// <param name="size">The size of the render target, in physical pixels.</param>
    /// <param name="scissor">The pixels that may be drawn.</param>
    /// <param name="slot">The slot <see cref="Prepare"/> filled.</param>
    /// <param name="images">The Image quads prepared.</param>
    /// <param name="first">The index of the first to draw.</param>
    /// <param name="count">The number to draw, with no quad or Glyph Run drawn between them.</param>
    public void Draw(ID3D12GraphicsCommandList* list, D3D12_CPU_DESCRIPTOR_HANDLE target, PixelSize size, RECT scissor, int slot,
        ReadOnlySpan<ImageQuad> images, int first, int count)
    {
        list->OMSetRenderTargets(1, &target, false, null);
        var viewport = new D3D12_VIEWPORT { Width = size.Width, Height = size.Height, MaxDepth = 1 };
        list->RSSetViewports(1, &viewport);
        list->RSSetScissorRects(1, &scissor);

        list->SetPipelineState(ClipAddress != 0 ? ClippedPipeline() : _pipeline);
        list->SetGraphicsRootSignature(_rootSignature);
        var heap = Textures.Heap;
        list->SetDescriptorHeaps(1, &heap);
        var constants = stackalloc float[2] { size.Width, size.Height };
        list->SetGraphicsRoot32BitConstants(0, 2, constants, 0);
        if (ClipAddress != 0)
            list->SetGraphicsRootShaderResourceView(2, ClipAddress);

        list->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLESTRIP);
        var view = new D3D12_VERTEX_BUFFER_VIEW
        {
            BufferLocation = ((ID3D12Resource*)_buffers[slot])->GetGPUVirtualAddress(),
            SizeInBytes = (uint)(_capacities[slot] * sizeof(ImageInstance)),
            StrideInBytes = (uint)sizeof(ImageInstance),
        };
        list->IASetVertexBuffers(0, 1, &view);

        var end = first + count;
        while (first < end)
        {
            var picture = images[first].Picture;
            var next = first + 1;
            while (next < end && ReferenceEquals(images[next].Picture, picture))
                next++;

            list->SetGraphicsRootDescriptorTable(1, Textures.View(picture));
            list->DrawInstanced(4, (uint)(next - first), 0, (uint)first);
            first = next;
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Textures.Dispose();
        foreach (var buffer in _buffers)
            ((ID3D12Resource*)buffer)->Release();

        if (_clippedPipeline != null)
            _clippedPipeline->Release();

        _pipeline->Release();
        _rootSignature->Release();
    }

    /// <summary>Creates and maps the instance upload buffer of a slot.</summary>
    /// <param name="slot">The slot.</param>
    /// <param name="capacity">The number of Images the buffer holds.</param>
    private void CreateInstanceBuffer(int slot, int capacity)
    {
        var buffer = UploadBuffer.Create(_device, (long)capacity * sizeof(ImageInstance), out var mapped);
        _buffers[slot] = (nint)buffer;
        _mapped[slot] = (nint)mapped;
        _capacities[slot] = capacity;
    }

    /// <summary>Creates the root signature: the viewport size for the vertex shader, and a texture and the sampler for the pixel shader.</summary>
    /// <returns>The root signature.</returns>
    private ID3D12RootSignature* CreateRootSignature()
    {
        var range = new D3D12_DESCRIPTOR_RANGE
        {
            RangeType = D3D12_DESCRIPTOR_RANGE_TYPE_SRV,
            NumDescriptors = 1,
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
        var sampler = new D3D12_STATIC_SAMPLER_DESC
        {
            Filter = D3D12_FILTER_MIN_MAG_MIP_LINEAR,
            AddressU = D3D12_TEXTURE_ADDRESS_MODE_CLAMP,
            AddressV = D3D12_TEXTURE_ADDRESS_MODE_CLAMP,
            AddressW = D3D12_TEXTURE_ADDRESS_MODE_CLAMP,
            ComparisonFunc = D3D12_COMPARISON_FUNC_ALWAYS,
            MaxLOD = float.MaxValue,
            ShaderRegister = 0,
            ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL,
        };
        var desc = new D3D12_ROOT_SIGNATURE_DESC
        {
            NumParameters = 3,
            pParameters = parameters,
            NumStaticSamplers = 1,
            pStaticSamplers = &sampler,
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

    /// <summary>Creates the pipeline that draws textured quads with premultiplied-alpha blending in gamma sRGB.</summary>
    /// <param name="format">The format of the render targets.</param>
    /// <param name="pixel">The pixel shader.</param>
    /// <returns>The pipeline.</returns>
    private ID3D12PipelineState* CreatePipeline(DXGI_FORMAT format, CompiledShader pixel)
    {
        fixed (byte* vertexShader = _vertexShader.Bytecode)
        fixed (byte* pixelShader = pixel.Bytecode)
        {
            fixed (byte* rect = "RECT"u8)
            fixed (byte* radius = "RADIUS"u8)
            fixed (byte* shrinks = "SHRINKS"u8)
            fixed (byte* clip = "CLIP"u8)
            {
                var elements = stackalloc D3D12_INPUT_ELEMENT_DESC[4];
                elements[0] = QuadRenderer.Element(rect, DXGI_FORMAT_R32G32B32A32_FLOAT, 0);
                elements[1] = QuadRenderer.Element(radius, DXGI_FORMAT_R32_FLOAT, 16);
                elements[2] = QuadRenderer.Element(shrinks, DXGI_FORMAT_R32_FLOAT, 20);
                elements[3] = QuadRenderer.Element(clip, DXGI_FORMAT_R32_UINT, 24);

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
                desc.RTVFormats[0] = format;
                desc.RasterizerState.FillMode = D3D12_FILL_MODE_SOLID;
                desc.RasterizerState.CullMode = D3D12_CULL_MODE_NONE;
                desc.RasterizerState.DepthClipEnable = true;
                desc.BlendState.RenderTarget[0] = new D3D12_RENDER_TARGET_BLEND_DESC
                {
                    BlendEnable = true,
                    SrcBlend = D3D12_BLEND_ONE,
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

    /// <summary>One Image quad as the vertex shader reads it.</summary>
    /// <param name="Bounds">The rectangle, in physical pixels.</param>
    /// <param name="CornerRadius">The radius of every corner, in physical pixels.</param>
    /// <param name="Shrinks">Whether the picture is scaled down, as <c>1</c> or <c>0</c>.</param>
    /// <param name="Clip">The index of the clip the Image is drawn within.</param>
    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct ImageInstance(Rect Bounds, float CornerRadius, float Shrinks, uint Clip);
}
