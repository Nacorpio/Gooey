using System.Runtime.InteropServices;
using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;
using static ChatListSpike.GpuWindow;
using static TerraFX.Interop.DirectX.D3D_PRIMITIVE_TOPOLOGY;
using static TerraFX.Interop.DirectX.D3D_ROOT_SIGNATURE_VERSION;
using static TerraFX.Interop.DirectX.D3D12_BLEND;
using static TerraFX.Interop.DirectX.D3D12_BLEND_OP;
using static TerraFX.Interop.DirectX.D3D12_COMMAND_LIST_TYPE;
using static TerraFX.Interop.DirectX.D3D12_CULL_MODE;
using static TerraFX.Interop.DirectX.D3D12_DESCRIPTOR_HEAP_FLAGS;
using static TerraFX.Interop.DirectX.D3D12_DESCRIPTOR_HEAP_TYPE;
using static TerraFX.Interop.DirectX.D3D12_DESCRIPTOR_RANGE_TYPE;
using static TerraFX.Interop.DirectX.D3D12_FILL_MODE;
using static TerraFX.Interop.DirectX.D3D12_HEAP_FLAGS;
using static TerraFX.Interop.DirectX.D3D12_HEAP_TYPE;
using static TerraFX.Interop.DirectX.D3D12_INPUT_CLASSIFICATION;
using static TerraFX.Interop.DirectX.D3D12_LOGIC_OP;
using static TerraFX.Interop.DirectX.D3D12_PRIMITIVE_TOPOLOGY_TYPE;
using static TerraFX.Interop.DirectX.D3D12_RESOURCE_BARRIER_TYPE;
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

namespace ChatListSpike.A;

/// <summary>PROTOTYPE. One instanced quad: a rounded rectangle or a glyph. 48 bytes.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct QuadInstance
{
    public float X;
    public float Y;
    public float Width;
    public float Height;
    public float U0;
    public float V0;
    public float U1;
    public float V1;
    public uint Color;
    public uint Kind;
    public float Radius;
    public float Padding;
}

/// <summary>
/// PROTOTYPE. Variant A: walks the struct arrays of <see cref="ElementStore"/> and draws every visible
/// bubble and glyph as one instanced draw call into a persistently mapped upload buffer (ADR-0002).
/// </summary>
public sealed unsafe class QuadRenderer : IChatListRenderer
{
    private const int MaxInstances = 65536;

    private const string ShaderSource = """
        cbuffer Constants : register(b0) { float2 Viewport; float2 Unused; };
        Texture2D<float> Atlas : register(t0);
        struct VertexInput { float4 rect : RECT; float4 uv : UV; float4 color : COLOR; uint kind : KIND; float radius : RADIUS; uint vertex : SV_VertexID; };
        struct PixelInput { float4 position : SV_Position; float2 local : LOCAL; float2 uv : UV; nointerpolation float4 color : COLOR;
            nointerpolation uint kind : KIND; nointerpolation float2 halfSize : HALFSIZE; nointerpolation float radius : RADIUS; };
        PixelInput vs(VertexInput input)
        {
            float2 corner = float2(input.vertex & 1, input.vertex >> 1);
            float2 position = input.rect.xy + corner * input.rect.zw;
            PixelInput output;
            output.position = float4(position / Viewport * float2(2, -2) + float2(-1, 1), 0, 1);
            output.local = (corner - 0.5) * input.rect.zw;
            output.uv = lerp(input.uv.xy, input.uv.zw, corner);
            output.color = input.color;
            output.kind = input.kind;
            output.halfSize = input.rect.zw * 0.5;
            output.radius = input.radius;
            return output;
        }
        float4 ps(PixelInput input) : SV_Target
        {
            float coverage;
            if (input.kind == 1)
            {
                // DirectWrite returns linear coverage; this is the enhanced-contrast curve Direct2D applies
                // to grayscale text, so dark text on a light background is not drawn too thin.
                float raw = Atlas.Load(int3(input.uv, 0));
                coverage = raw * 1.5 / (raw * 0.5 + 1.0);
            }
            else
            {
                float2 q = abs(input.local) - input.halfSize + input.radius;
                float distance = length(max(q, 0)) + min(max(q.x, q.y), 0) - input.radius;
                coverage = saturate(0.5 - distance);
            }
            return float4(input.color.rgb, input.color.a * coverage);
        }
        """;

    private readonly ElementStore _store = new();
    private readonly GlyphAtlas _atlas = new();
    private readonly Shaper _shaper = new();
    private readonly ID3D12Device* _device;
    private readonly ID3D12RootSignature* _rootSignature;
    private readonly ID3D12PipelineState* _pipeline;
    private readonly ID3D12DescriptorHeap* _rtvHeap;
    private readonly ID3D12DescriptorHeap* _srvHeap;
    private readonly uint _rtvSize;
    private readonly ID3D12Resource* _atlasTexture;
    private readonly ID3D12Resource* _atlasUpload;
    private readonly byte* _atlasUploadData;
    private readonly ID3D12Resource*[] _instanceBuffers = new ID3D12Resource*[BufferCount];
    private readonly QuadInstance*[] _instanceData = new QuadInstance*[BufferCount];
    private readonly ID3D12CommandAllocator*[] _allocators = new ID3D12CommandAllocator*[BufferCount];
    private readonly ID3D12GraphicsCommandList* _list;
    private bool _atlasUploaded;
    private int _lastInstanceCount;

    /// <summary>Creates the store, the atlas and every GPU object the renderer needs.</summary>
    public QuadRenderer(GpuWindow window)
    {
        _device = window.Device;
        _rootSignature = CreateRootSignature();
        _pipeline = CreatePipeline();

        var rtvDesc = new D3D12_DESCRIPTOR_HEAP_DESC { Type = D3D12_DESCRIPTOR_HEAP_TYPE_RTV, NumDescriptors = BufferCount };
        ID3D12DescriptorHeap* rtvHeap;
        Check(_device->CreateDescriptorHeap(&rtvDesc, __uuidof<ID3D12DescriptorHeap>(), (void**)&rtvHeap));
        _rtvHeap = rtvHeap;
        _rtvSize = _device->GetDescriptorHandleIncrementSize(D3D12_DESCRIPTOR_HEAP_TYPE_RTV);
        for (var i = 0; i < BufferCount; i++)
            _device->CreateRenderTargetView(window.GetBuffer(i), null, RtvHandle(i));

        var srvDesc = new D3D12_DESCRIPTOR_HEAP_DESC
        {
            Type = D3D12_DESCRIPTOR_HEAP_TYPE_CBV_SRV_UAV,
            NumDescriptors = 1,
            Flags = D3D12_DESCRIPTOR_HEAP_FLAG_SHADER_VISIBLE,
        };
        ID3D12DescriptorHeap* srvHeap;
        Check(_device->CreateDescriptorHeap(&srvDesc, __uuidof<ID3D12DescriptorHeap>(), (void**)&srvHeap));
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
        };
        _atlasTexture = CreateResource(D3D12_HEAP_TYPE_DEFAULT, &textureDesc, D3D12_RESOURCE_STATE_COPY_DEST);
        _device->CreateShaderResourceView(_atlasTexture, null, _srvHeap->GetCPUDescriptorHandleForHeapStart());
        _atlasUpload = CreateBuffer((ulong)GlyphAtlas.Size * GlyphAtlas.Size);
        _atlasUploadData = (byte*)Map(_atlasUpload);

        for (var i = 0; i < BufferCount; i++)
        {
            _instanceBuffers[i] = CreateBuffer((ulong)(MaxInstances * sizeof(QuadInstance)));
            _instanceData[i] = (QuadInstance*)Map(_instanceBuffers[i]);
            ID3D12CommandAllocator* allocator;
            Check(_device->CreateCommandAllocator(D3D12_COMMAND_LIST_TYPE_DIRECT, __uuidof<ID3D12CommandAllocator>(), (void**)&allocator));
            _allocators[i] = allocator;
        }

        ID3D12GraphicsCommandList* list;
        Check(_device->CreateCommandList(0, D3D12_COMMAND_LIST_TYPE_DIRECT, _allocators[0], _pipeline, __uuidof<ID3D12GraphicsCommandList>(), (void**)&list));
        list->Close();
        _list = list;
    }

    /// <inheritdoc/>
    public int ContentHeight => _store.ContentHeight;

    /// <inheritdoc/>
    public void Render(GpuWindow window, double scrollOffset)
    {
        var index = window.BackBufferIndex;
        var instances = _instanceData[index];
        var count = 0;
        var span = Scenario.ColumnSpan(ContentHeight);
        for (var column = 0; column < Scenario.Columns; column++)
            count = BuildInstances(instances, count, (int)scrollOffset + column * span, column * Scenario.ColumnWidth);
        _lastInstanceCount = count;

        var allocator = _allocators[index];
        Check(allocator->Reset());
        Check(_list->Reset(allocator, _pipeline));
        window.TimestampBegin(_list);

        if (_atlas.Dirty)
            UploadAtlas(window);

        var backBuffer = window.BackBuffer;
        Transition(backBuffer, D3D12_RESOURCE_STATE_PRESENT, D3D12_RESOURCE_STATE_RENDER_TARGET);
        var rtv = RtvHandle(index);
        _list->OMSetRenderTargets(1, &rtv, false, null);
        var clear = stackalloc float[] { 1, 1, 1, 1 };
        _list->ClearRenderTargetView(rtv, clear, 0, null);

        var viewport = new D3D12_VIEWPORT { Width = window.Width, Height = window.Height, MaxDepth = 1 };
        var scissor = new RECT(0, 0, window.Width, window.Height);
        _list->RSSetViewports(1, &viewport);
        _list->RSSetScissorRects(1, &scissor);
        _list->SetGraphicsRootSignature(_rootSignature);
        var heap = _srvHeap;
        _list->SetDescriptorHeaps(1, &heap);
        var constants = stackalloc float[] { window.Width, window.Height, 0, 0 };
        _list->SetGraphicsRoot32BitConstants(0, 4, constants, 0);
        _list->SetGraphicsRootDescriptorTable(1, _srvHeap->GetGPUDescriptorHandleForHeapStart());
        _list->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLESTRIP);
        var view = new D3D12_VERTEX_BUFFER_VIEW
        {
            BufferLocation = _instanceBuffers[index]->GetGPUVirtualAddress(),
            SizeInBytes = (uint)(count * sizeof(QuadInstance)),
            StrideInBytes = (uint)sizeof(QuadInstance),
        };
        _list->IASetVertexBuffers(0, 1, &view);
        _list->DrawInstanced(4, (uint)count, 0, 0);
        Transition(backBuffer, D3D12_RESOURCE_STATE_RENDER_TARGET, D3D12_RESOURCE_STATE_PRESENT);
        window.TimestampEnd(_list);

        Check(_list->Close());
        var lists = (ID3D12CommandList*)_list;
        window.Queue->ExecuteCommandLists(1, &lists);
    }

    /// <inheritdoc/>
    public string Describe() =>
        $"struct arrays + D3D12 instanced quads; GPU {_atlas.GlyphCount} atlas glyphs, {_lastInstanceCount} quads in the last frame";

    /// <inheritdoc/>
    public void Dispose()
    {
        for (var i = 0; i < BufferCount; i++)
        {
            _instanceBuffers[i]->Release();
            _allocators[i]->Release();
        }

        _list->Release();
        _atlasUpload->Release();
        _atlasTexture->Release();
        _srvHeap->Release();
        _rtvHeap->Release();
        _pipeline->Release();
        _rootSignature->Release();
        _shaper.Dispose();
        _atlas.Dispose();
    }

    private int BuildInstances(QuadInstance* instances, int count, int offset, int columnX)
    {
        var bottom = offset + Scenario.ViewportHeight;
        var textColor = ToRgba(Scenario.TextColor);

        for (var id = _store.FirstVisible(offset); id < Scenario.MessageCount && _store.Top[id] < bottom; id++)
        {
            var glyph = _store.EnsureShaped(id, _shaper);
            var lineCount = _store.LineCount[id];
            var textWidth = _store.TextWidth[id];
            var x = columnX + Scenario.BubbleX(id, textWidth);
            var y = _store.Top[id] - offset;

            ref var bubble = ref instances[count++];
            bubble.X = x;
            bubble.Y = y;
            bubble.Width = textWidth + 2 * Scenario.BubblePaddingX;
            bubble.Height = Scenario.MessageHeight(lineCount);
            bubble.Color = ToRgba(Scenario.BubbleColor(id));
            bubble.Kind = 0;
            bubble.Radius = Scenario.BubbleRadius;

            var penX = x + Scenario.BubblePaddingX;
            var baseline = y + Scenario.BubblePaddingY + Scenario.Baseline;
            var firstLine = _store.FirstLine[id];
            for (var j = 0; j < lineCount; j++, baseline += Scenario.LineHeight)
            {
                var glyphCount = _store.LineGlyphCount[firstLine + j];
                for (var k = 0; k < glyphCount; k++, glyph++)
                {
                    var pen = penX + _store.ArenaX[glyph];
                    var whole = MathF.Floor(pen);
                    var bin = (int)((pen - whole) * GlyphAtlas.SubpixelBins + 0.5f);
                    if (bin == GlyphAtlas.SubpixelBins)
                    {
                        whole += 1;
                        bin = 0;
                    }

                    ref readonly var atlasGlyph = ref _atlas.Get(_store.ArenaGlyph[glyph], bin);
                    if (atlasGlyph.Width == 0 || count == MaxInstances)
                        continue;

                    ref var quad = ref instances[count++];
                    quad.X = whole + atlasGlyph.Left;
                    quad.Y = baseline + atlasGlyph.Top;
                    quad.Width = atlasGlyph.Width;
                    quad.Height = atlasGlyph.Height;
                    quad.U0 = atlasGlyph.X;
                    quad.V0 = atlasGlyph.Y;
                    quad.U1 = atlasGlyph.X + atlasGlyph.Width;
                    quad.V1 = atlasGlyph.Y + atlasGlyph.Height;
                    quad.Color = textColor;
                    quad.Kind = 1;
                }
            }
        }

        return count;
    }

    private void UploadAtlas(GpuWindow window)
    {
        // The upload buffer may still be read by a copy from an earlier frame. This happens only while
        // new glyphs appear, so waiting is simpler than ring-buffering the upload.
        window.WaitIdle();
        fixed (byte* pixels = _atlas.Pixels)
            Buffer.MemoryCopy(pixels, _atlasUploadData, _atlas.Pixels.Length, _atlas.Pixels.Length);

        if (_atlasUploaded)
            Transition(_atlasTexture, D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE, D3D12_RESOURCE_STATE_COPY_DEST);

        var destination = new D3D12_TEXTURE_COPY_LOCATION { pResource = _atlasTexture, Type = D3D12_TEXTURE_COPY_TYPE_SUBRESOURCE_INDEX };
        destination.Anonymous.SubresourceIndex = 0;
        var source = new D3D12_TEXTURE_COPY_LOCATION { pResource = _atlasUpload, Type = D3D12_TEXTURE_COPY_TYPE_PLACED_FOOTPRINT };
        source.Anonymous.PlacedFootprint.Footprint = new D3D12_SUBRESOURCE_FOOTPRINT
        {
            Format = DXGI_FORMAT_R8_UNORM,
            Width = GlyphAtlas.Size,
            Height = GlyphAtlas.Size,
            Depth = 1,
            RowPitch = GlyphAtlas.Size,
        };
        _list->CopyTextureRegion(&destination, 0, 0, 0, &source, null);
        Transition(_atlasTexture, D3D12_RESOURCE_STATE_COPY_DEST, D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);
        _atlasUploaded = true;
        _atlas.Dirty = false;
    }

    private void Transition(ID3D12Resource* resource, D3D12_RESOURCE_STATES before, D3D12_RESOURCE_STATES after)
    {
        var barrier = new D3D12_RESOURCE_BARRIER { Type = D3D12_RESOURCE_BARRIER_TYPE_TRANSITION };
        barrier.Anonymous.Transition.pResource = resource;
        barrier.Anonymous.Transition.Subresource = D3D12.D3D12_RESOURCE_BARRIER_ALL_SUBRESOURCES;
        barrier.Anonymous.Transition.StateBefore = before;
        barrier.Anonymous.Transition.StateAfter = after;
        _list->ResourceBarrier(1, &barrier);
    }

    private D3D12_CPU_DESCRIPTOR_HANDLE RtvHandle(int index)
    {
        var handle = _rtvHeap->GetCPUDescriptorHandleForHeapStart();
        handle.ptr += (nuint)(index * _rtvSize);
        return handle;
    }

    private ID3D12Resource* CreateResource(D3D12_HEAP_TYPE heapType, D3D12_RESOURCE_DESC* desc, D3D12_RESOURCE_STATES state)
    {
        var heap = new D3D12_HEAP_PROPERTIES { Type = heapType };
        ID3D12Resource* resource;
        Check(_device->CreateCommittedResource(&heap, D3D12_HEAP_FLAG_NONE, desc, state, null, __uuidof<ID3D12Resource>(), (void**)&resource));
        return resource;
    }

    private ID3D12Resource* CreateBuffer(ulong size)
    {
        var desc = new D3D12_RESOURCE_DESC
        {
            Dimension = D3D12_RESOURCE_DIMENSION_BUFFER,
            Width = size,
            Height = 1,
            DepthOrArraySize = 1,
            MipLevels = 1,
            SampleDesc = new DXGI_SAMPLE_DESC(1, 0),
            Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR,
        };
        return CreateResource(D3D12_HEAP_TYPE_UPLOAD, &desc, D3D12_RESOURCE_STATE_GENERIC_READ);
    }

    private static void* Map(ID3D12Resource* resource)
    {
        void* data;
        var range = new D3D12_RANGE();
        Check(resource->Map(0, &range, &data));
        return data;
    }

    private ID3D12RootSignature* CreateRootSignature()
    {
        var range = new D3D12_DESCRIPTOR_RANGE
        {
            RangeType = D3D12_DESCRIPTOR_RANGE_TYPE_SRV,
            NumDescriptors = 1,
        };
        var parameters = stackalloc D3D12_ROOT_PARAMETER[2];
        parameters[0] = new D3D12_ROOT_PARAMETER { ParameterType = D3D12_ROOT_PARAMETER_TYPE_32BIT_CONSTANTS, ShaderVisibility = D3D12_SHADER_VISIBILITY_VERTEX };
        parameters[0].Anonymous.Constants = new D3D12_ROOT_CONSTANTS { ShaderRegister = 0, Num32BitValues = 4 };
        parameters[1] = new D3D12_ROOT_PARAMETER { ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE, ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL };
        parameters[1].Anonymous.DescriptorTable = new D3D12_ROOT_DESCRIPTOR_TABLE { NumDescriptorRanges = 1, pDescriptorRanges = &range };
        var desc = new D3D12_ROOT_SIGNATURE_DESC
        {
            NumParameters = 2,
            pParameters = parameters,
            Flags = D3D12_ROOT_SIGNATURE_FLAG_ALLOW_INPUT_ASSEMBLER_INPUT_LAYOUT,
        };

        ID3DBlob* blob;
        ID3DBlob* error;
        Check(D3D12SerializeRootSignature(&desc, D3D_ROOT_SIGNATURE_VERSION_1, &blob, &error));
        ID3D12RootSignature* signature;
        Check(_device->CreateRootSignature(0, blob->GetBufferPointer(), blob->GetBufferSize(), __uuidof<ID3D12RootSignature>(), (void**)&signature));
        blob->Release();
        return signature;
    }

    private ID3D12PipelineState* CreatePipeline()
    {
        var vertexShader = Compile("vs"u8, "vs_5_0"u8);
        var pixelShader = Compile("ps"u8, "ps_5_0"u8);

        fixed (byte* rect = "RECT"u8)
        fixed (byte* uv = "UV"u8)
        fixed (byte* color = "COLOR"u8)
        fixed (byte* kind = "KIND"u8)
        fixed (byte* radius = "RADIUS"u8)
        {
            var elements = stackalloc D3D12_INPUT_ELEMENT_DESC[5];
            elements[0] = Element(rect, DXGI_FORMAT_R32G32B32A32_FLOAT, 0);
            elements[1] = Element(uv, DXGI_FORMAT_R32G32B32A32_FLOAT, 16);
            elements[2] = Element(color, DXGI_FORMAT_R8G8B8A8_UNORM, 32);
            elements[3] = Element(kind, DXGI_FORMAT_R32_UINT, 36);
            elements[4] = Element(radius, DXGI_FORMAT_R32_FLOAT, 40);

            var desc = new D3D12_GRAPHICS_PIPELINE_STATE_DESC
            {
                pRootSignature = _rootSignature,
                VS = new D3D12_SHADER_BYTECODE { pShaderBytecode = vertexShader->GetBufferPointer(), BytecodeLength = vertexShader->GetBufferSize() },
                PS = new D3D12_SHADER_BYTECODE { pShaderBytecode = pixelShader->GetBufferPointer(), BytecodeLength = pixelShader->GetBufferSize() },
                SampleMask = uint.MaxValue,
                PrimitiveTopologyType = D3D12_PRIMITIVE_TOPOLOGY_TYPE_TRIANGLE,
                NumRenderTargets = 1,
                SampleDesc = new DXGI_SAMPLE_DESC(1, 0),
                InputLayout = new D3D12_INPUT_LAYOUT_DESC { pInputElementDescs = elements, NumElements = 5 },
            };
            desc.RTVFormats[0] = Format;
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
                RenderTargetWriteMask = 0xF,
            };

            ID3D12PipelineState* pipeline;
            Check(_device->CreateGraphicsPipelineState(&desc, __uuidof<ID3D12PipelineState>(), (void**)&pipeline));
            vertexShader->Release();
            pixelShader->Release();
            return pipeline;
        }
    }

    private static D3D12_INPUT_ELEMENT_DESC Element(byte* name, DXGI_FORMAT format, uint offset) => new()
    {
        SemanticName = (sbyte*)name,
        Format = format,
        AlignedByteOffset = offset,
        InputSlotClass = D3D12_INPUT_CLASSIFICATION_PER_INSTANCE_DATA,
        InstanceDataStepRate = 1,
    };

    private static ID3DBlob* Compile(ReadOnlySpan<byte> entry, ReadOnlySpan<byte> target)
    {
        var source = System.Text.Encoding.UTF8.GetBytes(ShaderSource);
        ID3DBlob* code;
        ID3DBlob* errors;
        HRESULT result;
        fixed (byte* sourcePointer = source)
        fixed (byte* entryPointer = entry)
        fixed (byte* targetPointer = target)
        {
            result = D3DCompile(sourcePointer, (nuint)source.Length, null, null, null, (sbyte*)entryPointer, (sbyte*)targetPointer,
                D3DCOMPILE.D3DCOMPILE_OPTIMIZATION_LEVEL3, 0, &code, &errors);
        }

        if (result.FAILED)
            throw new InvalidOperationException(Marshal.PtrToStringAnsi((nint)errors->GetBufferPointer()));

        return code;
    }

    private static uint ToRgba(uint argb) =>
        (argb & 0xFF00FF00) | ((argb & 0xFF) << 16) | ((argb >> 16) & 0xFF);
}
