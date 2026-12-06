using System.Runtime.InteropServices;
using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;
using static TerraFX.Interop.DirectX.D3D_PRIMITIVE_TOPOLOGY;
using static TerraFX.Interop.DirectX.D3D_ROOT_SIGNATURE_VERSION;
using static TerraFX.Interop.DirectX.D3D12_BLEND;
using static TerraFX.Interop.DirectX.D3D12_BLEND_OP;
using static TerraFX.Interop.DirectX.D3D12_CULL_MODE;
using static TerraFX.Interop.DirectX.D3D12_FILL_MODE;
using static TerraFX.Interop.DirectX.D3D12_HEAP_FLAGS;
using static TerraFX.Interop.DirectX.D3D12_HEAP_TYPE;
using static TerraFX.Interop.DirectX.D3D12_INPUT_CLASSIFICATION;
using static TerraFX.Interop.DirectX.D3D12_LOGIC_OP;
using static TerraFX.Interop.DirectX.D3D12_PRIMITIVE_TOPOLOGY_TYPE;
using static TerraFX.Interop.DirectX.D3D12_RESOURCE_DIMENSION;
using static TerraFX.Interop.DirectX.D3D12_RESOURCE_STATES;
using static TerraFX.Interop.DirectX.D3D12_ROOT_PARAMETER_TYPE;
using static TerraFX.Interop.DirectX.D3D12_ROOT_SIGNATURE_FLAGS;
using static TerraFX.Interop.DirectX.D3D12_SHADER_VISIBILITY;
using static TerraFX.Interop.DirectX.D3D12_TEXTURE_LAYOUT;
using static TerraFX.Interop.DirectX.DirectX;
using static TerraFX.Interop.DirectX.DXGI_FORMAT;
using static TerraFX.Interop.Windows.Windows;

namespace Gooey.Rendering.D3D12;

/// <summary>Draws a frame's quads as instanced draw calls, each quad shaded as an antialiased rounded rectangle (ADR-0002).</summary>
/// <remarks>
/// <para>
/// Each slot owns a persistently mapped upload buffer that the quads are copied into as they are, so a frame allocates
/// nothing once the buffer is large enough. The quads between two Glyph Runs are drawn by one instanced draw call. A
/// surface uses one slot per frame in flight and must only upload into a slot whose previous frame the GPU has finished.
/// </para>
/// </remarks>
internal sealed unsafe class QuadRenderer : IDisposable
{
    /// <summary>The number of quads an upload buffer holds before it first grows.</summary>
    private const int InitialCapacity = 256;

    /// <summary>The offset of <see cref="Quad.Bounds"/> in a <see cref="Quad"/>, in bytes.</summary>
    private const uint BoundsOffset = 0;

    /// <summary>The offset of <see cref="Quad.Color"/> in a <see cref="Quad"/>, in bytes.</summary>
    private const uint ColorOffset = 16;

    /// <summary>The offset of <see cref="Quad.CornerRadius"/> in a <see cref="Quad"/>, in bytes.</summary>
    private const uint CornerRadiusOffset = 32;

    /// <summary>The offset of <see cref="Quad.ClipIndex"/> in a <see cref="Quad"/>, in bytes.</summary>
    private const uint ClipOffset = 36;

    /// <summary>
    /// The shader. Each quad is drawn one pixel larger on every side than its rectangle, so the antialiased edge is never
    /// clipped when the rectangle does not sit on whole pixels; the pixel shader turns the signed distance to the rounded
    /// rectangle into coverage.
    /// </summary>
    private const string Common = """
        cbuffer Constants : register(b0) { float2 Viewport; };
        struct VertexInput { float4 rect : RECT; float4 color : COLOR; float radius : RADIUS; uint clip : CLIP; uint vertex : SV_VertexID; };
        struct PixelInput { float4 position : SV_Position; float2 local : LOCAL; nointerpolation float4 color : COLOR;
            nointerpolation float2 halfSize : HALFSIZE; nointerpolation float radius : RADIUS; nointerpolation uint clip : CLIP; };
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
            output.color = input.color;
            output.halfSize = halfSize;
            output.radius = min(input.radius, min(halfSize.x, halfSize.y));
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
            return float4(input.color.rgb, input.color.a * coverage);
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

    /// <summary>The root signature: the viewport size as root constants.</summary>
    private readonly ID3D12RootSignature* _rootSignature;

    /// <summary>The pipeline that draws quads with straight-alpha blending.</summary>
    private readonly ID3D12PipelineState* _pipeline;

    /// <summary>The pipeline of frames with clips, created when the first one needs it.</summary>
    private ID3D12PipelineState* _clippedPipeline;

    /// <summary>The format of the render target views the pipelines draw into.</summary>
    private readonly DXGI_FORMAT _targetFormat;

    /// <summary>The upload buffer of each slot.</summary>
    private readonly ID3D12Resource*[] _buffers;

    /// <summary>The mapped memory of each slot's upload buffer.</summary>
    private readonly Quad*[] _mapped;

    /// <summary>The number of quads each slot's upload buffer holds.</summary>
    private readonly int[] _capacities;

    /// <summary>The vertex shader, compiled once per process.</summary>
    private static readonly CompiledShader _vertexShader = new(static () => Compile(VertexSource, "vs"u8, "vs_5_0"u8));

    /// <summary>The pixel shader, compiled once per process.</summary>
    private static readonly CompiledShader _pixelShader = new(static () => Compile(PixelSource, "ps"u8, "ps_5_0"u8));

    /// <summary>The pixel shader of frames with clips, compiled when the first one needs it.</summary>
    private static readonly CompiledShader _clippedPixelShader = new(static () => Compile(ClippedPixelSource, "ps"u8, "ps_5_0"u8));

    /// <summary>Creates a quad renderer that is ready to draw into any slot.</summary>
    /// <param name="device">The device that creates and owns every GPU object of the renderer.</param>
    /// <param name="format">The format of the render targets drawn into.</param>
    /// <param name="slotCount">The number of frames that may be in flight at once.</param>
    /// <exception cref="COMException">Direct3D 12 failed.</exception>
    /// <exception cref="InvalidOperationException">The shader did not compile.</exception>
    public QuadRenderer(ID3D12Device* device, DXGI_FORMAT format, int slotCount)
    {
        // The input layout reads Quad's fields at fixed offsets, so a change to Quad, Rect or Color must fail loudly here.
        if (sizeof(Quad) != ClipOffset + sizeof(uint))
            throw new InvalidOperationException($"A Quad is {sizeof(Quad)} bytes, but the quad input layout expects {ClipOffset + sizeof(uint)}.");

        _device = device;
        _rootSignature = CreateRootSignature();
        _targetFormat = format;
        _pipeline = CreatePipeline(format, _pixelShader);

        _buffers = new ID3D12Resource*[slotCount];
        _mapped = new Quad*[slotCount];
        _capacities = new int[slotCount];
        for (var slot = 0; slot < slotCount; slot++)
            CreateBuffer(slot, InitialCapacity);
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

    /// <summary>Grows a slot's upload buffer when it is too small to hold a number of quads.</summary>
    /// <param name="slot">The slot whose upload buffer the GPU has finished reading.</param>
    /// <param name="count">The number of quads.</param>
    public void Reserve(int slot, int count)
    {
        if (count <= _capacities[slot])
            return;

        _buffers[slot]->Release();
        CreateBuffer(slot, Math.Max(count, _capacities[slot] * 2));
    }

    /// <summary>Copies a whole draw list of quads into a slot's upload buffer.</summary>
    /// <param name="slot">The slot, which <see cref="Reserve"/> has sized.</param>
    /// <param name="quads">The quads, back to front.</param>
    public void Upload(int slot, ReadOnlySpan<Quad> quads) => quads.CopyTo(new Span<Quad>(_mapped[slot], _capacities[slot]));

    /// <summary>Copies one quad into a slot's upload buffer.</summary>
    /// <param name="slot">The slot, which <see cref="Reserve"/> has sized.</param>
    /// <param name="index">The place of the quad in the buffer.</param>
    /// <param name="quad">The quad.</param>
    public void Upload(int slot, int index, in Quad quad) => _mapped[slot][index] = quad;

    /// <summary>Records a range of the quads last uploaded into a slot, over what the render target already holds.</summary>
    /// <param name="list">The command list, open for recording.</param>
    /// <param name="target">The render target view, in the render target state.</param>
    /// <param name="size">The size of the render target, in physical pixels.</param>
    /// <param name="scissor">The pixels that may be drawn.</param>
    /// <param name="slot">The slot the quads were uploaded into.</param>
    /// <param name="start">The index of the first quad to draw.</param>
    /// <param name="count">The number of quads to draw.</param>
    public void Draw(ID3D12GraphicsCommandList* list, D3D12_CPU_DESCRIPTOR_HANDLE target, PixelSize size, RECT scissor, int slot, int start, int count)
    {
        if (count == 0)
            return;

        list->OMSetRenderTargets(1, &target, false, null);
        var viewport = new D3D12_VIEWPORT { Width = size.Width, Height = size.Height, MaxDepth = 1 };
        list->RSSetViewports(1, &viewport);
        list->RSSetScissorRects(1, &scissor);

        list->SetPipelineState(ClipAddress != 0 ? ClippedPipeline() : _pipeline);
        list->SetGraphicsRootSignature(_rootSignature);
        var constants = stackalloc float[2] { size.Width, size.Height };
        list->SetGraphicsRoot32BitConstants(0, 2, constants, 0);
        if (ClipAddress != 0)
            list->SetGraphicsRootShaderResourceView(1, ClipAddress);

        list->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLESTRIP);
        var view = new D3D12_VERTEX_BUFFER_VIEW
        {
            BufferLocation = _buffers[slot]->GetGPUVirtualAddress(),
            SizeInBytes = (uint)(_capacities[slot] * sizeof(Quad)),
            StrideInBytes = (uint)sizeof(Quad),
        };
        list->IASetVertexBuffers(0, 1, &view);
        list->DrawInstanced(4, (uint)count, 0, (uint)start);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var buffer in _buffers)
            buffer->Release();

        if (_clippedPipeline != null)
            _clippedPipeline->Release();

        _pipeline->Release();
        _rootSignature->Release();
    }

    /// <summary>Creates and maps the upload buffer of a slot.</summary>
    /// <param name="slot">The slot.</param>
    /// <param name="capacity">The number of quads the buffer holds.</param>
    private void CreateBuffer(int slot, int capacity)
    {
        var desc = new D3D12_RESOURCE_DESC
        {
            Dimension = D3D12_RESOURCE_DIMENSION_BUFFER,
            Width = (ulong)(capacity * sizeof(Quad)),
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

        void* mapped;
        var nothingRead = new D3D12_RANGE();
        Direct3D12Surface.ThrowIfFailed(buffer->Map(0, &nothingRead, &mapped));

        _buffers[slot] = buffer;
        _mapped[slot] = (Quad*)mapped;
        _capacities[slot] = capacity;
    }

    /// <summary>Creates the root signature, which passes the viewport size to the vertex shader and the clips to the pixel shader.</summary>
    /// <returns>The root signature.</returns>
    private ID3D12RootSignature* CreateRootSignature()
    {
        var parameters = stackalloc D3D12_ROOT_PARAMETER[2];
        parameters[0] = new D3D12_ROOT_PARAMETER
        {
            ParameterType = D3D12_ROOT_PARAMETER_TYPE_32BIT_CONSTANTS,
            ShaderVisibility = D3D12_SHADER_VISIBILITY_VERTEX,
        };
        parameters[0].Constants = new D3D12_ROOT_CONSTANTS { ShaderRegister = 0, Num32BitValues = 2 };
        parameters[1] = ClipParameter();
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

    /// <summary>Describes the root parameter that gives the pixel shader the buffer of clips.</summary>
    /// <returns>The root parameter.</returns>
    internal static D3D12_ROOT_PARAMETER ClipParameter()
    {
        var parameter = new D3D12_ROOT_PARAMETER
        {
            ParameterType = D3D12_ROOT_PARAMETER_TYPE_SRV,
            ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL,
        };
        parameter.Descriptor = new D3D12_ROOT_DESCRIPTOR { ShaderRegister = ClipShader.Register, RegisterSpace = 0 };

        return parameter;
    }

    /// <summary>Gets the pipeline of frames with clips, creating it the first time.</summary>
    /// <returns>The pipeline.</returns>
    private ID3D12PipelineState* ClippedPipeline()
    {
        if (_clippedPipeline == null)
            _clippedPipeline = CreatePipeline(_targetFormat, _clippedPixelShader);

        return _clippedPipeline;
    }

    /// <summary>Creates the pipeline that draws quads with straight-alpha blending in gamma sRGB (ADR-0027).</summary>
    /// <param name="format">The format of the render targets.</param>
    /// <param name="pixel">The pixel shader.</param>
    /// <returns>The pipeline.</returns>
    private ID3D12PipelineState* CreatePipeline(DXGI_FORMAT format, CompiledShader pixel)
    {
        fixed (byte* vertexShader = _vertexShader.Bytecode)
        fixed (byte* pixelShader = pixel.Bytecode)
        {
            fixed (byte* rect = "RECT"u8)
            fixed (byte* color = "COLOR"u8)
            fixed (byte* radius = "RADIUS"u8)
            fixed (byte* clip = "CLIP"u8)
            {
                var elements = stackalloc D3D12_INPUT_ELEMENT_DESC[4];
                elements[0] = Element(rect, DXGI_FORMAT_R32G32B32A32_FLOAT, BoundsOffset);
                elements[1] = Element(color, DXGI_FORMAT_R32G32B32A32_FLOAT, ColorOffset);
                elements[2] = Element(radius, DXGI_FORMAT_R32_FLOAT, CornerRadiusOffset);
                elements[3] = Element(clip, DXGI_FORMAT_R32_UINT, ClipOffset);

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

    /// <summary>Describes one per-instance input of the vertex shader.</summary>
    /// <param name="name">The semantic name, as a null-terminated string.</param>
    /// <param name="format">The format of the value.</param>
    /// <param name="offset">The offset of the value in one instance, in bytes.</param>
    /// <returns>The input element.</returns>
    internal static D3D12_INPUT_ELEMENT_DESC Element(byte* name, DXGI_FORMAT format, uint offset) => new()
    {
        SemanticName = (sbyte*)name,
        Format = format,
        AlignedByteOffset = offset,
        InputSlotClass = D3D12_INPUT_CLASSIFICATION_PER_INSTANCE_DATA,
        InstanceDataStepRate = 1,
    };

    /// <summary>Compiles one entry point of a shader.</summary>
    /// <param name="source">The HLSL source.</param>
    /// <param name="entry">The entry point, as a null-terminated string.</param>
    /// <param name="target">The shader model, as a null-terminated string.</param>
    /// <returns>The bytecode.</returns>
    /// <exception cref="InvalidOperationException">The shader did not compile.</exception>
    internal static byte[] Compile(ReadOnlySpan<byte> source, ReadOnlySpan<byte> entry, ReadOnlySpan<byte> target)
    {
        ID3DBlob* code;
        ID3DBlob* errors = null;
        HRESULT result;
        fixed (byte* sourcePointer = source)
        fixed (byte* entryPointer = entry)
        fixed (byte* targetPointer = target)
        {
            result = D3DCompile(sourcePointer, (nuint)source.Length, null, null, null, (sbyte*)entryPointer, (sbyte*)targetPointer,
                D3DCOMPILE.D3DCOMPILE_OPTIMIZATION_LEVEL3, 0, &code, &errors);
        }

        var message = errors != null ? Marshal.PtrToStringAnsi((nint)errors->GetBufferPointer()) : null;
        if (errors != null)
            errors->Release();

        if (result.FAILED)
            throw new InvalidOperationException($"A shader did not compile: {message}");

        try
        {
            return new ReadOnlySpan<byte>(code->GetBufferPointer(), (int)code->GetBufferSize()).ToArray();
        }
        finally
        {
            code->Release();
        }
    }
}
