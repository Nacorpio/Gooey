using SkiaSharp;
using TerraFX.Interop.DirectX;
using static ChatListSpike.GpuWindow;
using static TerraFX.Interop.DirectX.D3D12_COMMAND_LIST_TYPE;
using static TerraFX.Interop.DirectX.D3D12_RESOURCE_BARRIER_TYPE;
using static TerraFX.Interop.DirectX.D3D12_RESOURCE_STATES;
using static TerraFX.Interop.Windows.Windows;

namespace ChatListSpike.B;

/// <summary>PROTOTYPE. One line of text as its own heap object, like a TextBlock.</summary>
public sealed class LineElement(string text)
{
    /// <summary>Gets the text of the line.</summary>
    public string Text { get; } = text;

    /// <summary>Gets or sets the shaped text, while the line is realized.</summary>
    public SKTextBlob? Blob { get; set; }

    /// <summary>Gets or sets the shaped width, in pixels.</summary>
    public float Width { get; set; }
}

/// <summary>PROTOTYPE. One message bubble as its own heap object, holding its line Elements.</summary>
public sealed class MessageElement(int id, int top, LineElement[] lines)
{
    /// <summary>Gets the message ID.</summary>
    public int Id { get; } = id;

    /// <summary>Gets the top edge in the list, in pixels.</summary>
    public int Top { get; } = top;

    /// <summary>Gets the line Elements.</summary>
    public LineElement[] Lines { get; } = lines;

    /// <summary>Gets the bubble height, in pixels.</summary>
    public int Height => Scenario.MessageHeight(Lines.Length);

    /// <summary>Gets or sets whether the lines are shaped and ready to draw.</summary>
    public bool Realized { get; set; }

    /// <summary>Gets or sets the widest line, in pixels.</summary>
    public float TextWidth { get; set; }
}

/// <summary>
/// PROTOTYPE. Variant B, the conventional design: one heap object per Element, virtualized by realizing
/// the visible messages and releasing the rest, drawn with SkiaSharp on Skia's Direct3D 12 backend.
/// </summary>
public sealed unsafe class SkiaRenderer : IChatListRenderer
{
    private readonly List<MessageElement> _messages = new(Scenario.MessageCount);
    private readonly Shaper _shaper = new();
    private readonly GRD3DBackendContext _backend;
    private readonly GRContext _context;
    private readonly GRBackendRenderTarget[] _targets = new GRBackendRenderTarget[BufferCount];
    private readonly SKSurface[] _surfaces = new SKSurface[BufferCount];
    private readonly SKTypeface _typeface;
    private readonly SKFont _font;
    private readonly SKPaint _bubblePaint = new() { IsAntialias = true };
    private readonly SKPaint _textPaint = new() { IsAntialias = true, Color = new SKColor(Scenario.TextColor) };
    private readonly SKTextBlobBuilder _builder = new();
    private readonly ushort[] _glyphs = new ushort[MessageSource.MaxLineLength * 2];
    private readonly float[] _x = new float[MessageSource.MaxLineLength * 2];
    private readonly SKPoint[] _positions = new SKPoint[MessageSource.MaxLineLength * 2];
    private readonly ID3D12CommandAllocator*[] _allocators = new ID3D12CommandAllocator*[BufferCount * 2];
    private readonly ID3D12GraphicsCommandList*[] _lists = new ID3D12GraphicsCommandList*[BufferCount * 2];
    private readonly int[] _oldFirst = new int[Scenario.Columns];
    private readonly int[] _oldEnd = new int[Scenario.Columns];
    private readonly int[] _newFirst = new int[Scenario.Columns];
    private readonly int[] _newEnd = new int[Scenario.Columns];

    /// <summary>Creates every message object and the Skia context on the window's device and queue.</summary>
    public SkiaRenderer(GpuWindow window)
    {
        var top = 0;
        Span<char> scratch = stackalloc char[MessageSource.MaxLineLength];
        for (var id = 0; id < Scenario.MessageCount; id++)
        {
            var lines = new LineElement[MessageSource.LineCount(id)];
            for (var j = 0; j < lines.Length; j++)
                lines[j] = new LineElement(new string(scratch[..MessageSource.WriteLine(id, j, scratch)]));

            var message = new MessageElement(id, top, lines);
            _messages.Add(message);
            top += message.Height + Scenario.Gap;
        }

        ContentHeight = top;

        _backend = new GRD3DBackendContext
        {
            Adapter = (nint)window.Adapter,
            Device = (nint)window.Device,
            Queue = (nint)window.Queue,
        };
        _context = GRContext.CreateDirect3D(_backend) ?? throw new InvalidOperationException("Skia could not create a Direct3D context.");

        for (var i = 0; i < BufferCount; i++)
        {
            var info = new GRD3DTextureResourceInfo
            {
                Resource = (nint)window.GetBuffer(i),
                ResourceState = (uint)D3D12_RESOURCE_STATE_RENDER_TARGET,
                Format = (uint)Format,
                SampleCount = 1,
                LevelCount = 1,
            };
            _targets[i] = new GRBackendRenderTarget(window.Width, window.Height, info);
            _surfaces[i] = SKSurface.Create(_context, _targets[i], GRSurfaceOrigin.TopLeft, SKColorType.Rgba8888)
                ?? throw new InvalidOperationException("Skia could not wrap the back buffer.");
        }

        for (var i = 0; i < _lists.Length; i++)
        {
            ID3D12CommandAllocator* allocator;
            Check(window.Device->CreateCommandAllocator(D3D12_COMMAND_LIST_TYPE_DIRECT, __uuidof<ID3D12CommandAllocator>(), (void**)&allocator));
            ID3D12GraphicsCommandList* list;
            Check(window.Device->CreateCommandList(0, D3D12_COMMAND_LIST_TYPE_DIRECT, allocator, null, __uuidof<ID3D12GraphicsCommandList>(), (void**)&list));
            list->Close();
            _allocators[i] = allocator;
            _lists[i] = list;
        }

        _typeface = SKTypeface.FromFile(Shaper.FontPath);
        _font = new SKFont(_typeface, Scenario.FontSize) { Subpixel = true, Edging = SKFontEdging.Antialias };
    }

    /// <inheritdoc/>
    public int ContentHeight { get; }

    /// <inheritdoc/>
    public void Render(GpuWindow window, double scrollOffset)
    {
        var span = Scenario.ColumnSpan(ContentHeight);
        for (var column = 0; column < Scenario.Columns; column++)
        {
            var offset = (int)scrollOffset + column * span;
            var first = FirstVisible(offset);
            var end = first;
            while (end < _messages.Count && _messages[end].Top < offset + Scenario.ViewportHeight)
                end++;

            _newFirst[column] = first;
            _newEnd[column] = end;
        }

        Virtualize();

        var index = window.BackBufferIndex;
        Barrier(window, index * 2, D3D12_RESOURCE_STATE_PRESENT, D3D12_RESOURCE_STATE_RENDER_TARGET);

        var canvas = _surfaces[index].Canvas;
        canvas.Clear(new SKColor(Scenario.BackgroundColor));
        for (var column = 0; column < Scenario.Columns; column++)
            DrawColumn(canvas, (int)scrollOffset + column * span, column * Scenario.ColumnWidth, _newFirst[column], _newEnd[column]);

        _context.Flush();
        _context.Submit();
        Barrier(window, index * 2 + 1, D3D12_RESOURCE_STATE_RENDER_TARGET, D3D12_RESOURCE_STATE_PRESENT);
    }

    private void DrawColumn(SKCanvas canvas, int offset, int columnX, int first, int end)
    {
        for (var i = first; i < end; i++)
        {
            var message = _messages[i];
            var x = columnX + Scenario.BubbleX(message.Id, message.TextWidth);
            var y = message.Top - offset;
            _bubblePaint.Color = new SKColor(Scenario.BubbleColor(message.Id));
            var rect = SKRect.Create(x, y, message.TextWidth + 2 * Scenario.BubblePaddingX, message.Height);
            canvas.DrawRoundRect(rect, Scenario.BubbleRadius, Scenario.BubbleRadius, _bubblePaint);

            var baseline = y + Scenario.BubblePaddingY + Scenario.Baseline;
            foreach (var line in message.Lines)
            {
                if (line.Blob != null)
                    canvas.DrawText(line.Blob, x + Scenario.BubblePaddingX, baseline, _textPaint);
                baseline += Scenario.LineHeight;
            }
        }
    }

    /// <inheritdoc/>
    public string Describe()
    {
        var realized = 0;
        for (var column = 0; column < Scenario.Columns; column++)
            realized += _oldEnd[column] - _oldFirst[column];
        return $"one heap object per Element + SkiaSharp {typeof(SKSurface).Assembly.GetName().Version} on Skia's Direct3D 12 backend; {realized} realized messages";
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var surface in _surfaces)
            surface.Dispose();
        foreach (var target in _targets)
            target.Dispose();
        _context.Dispose();
        _backend.Dispose();
        for (var i = 0; i < _lists.Length; i++)
        {
            _lists[i]->Release();
            _allocators[i]->Release();
        }

        _shaper.Dispose();
    }

    private int FirstVisible(int offset)
    {
        var low = 0;
        var high = _messages.Count - 1;
        while (low < high)
        {
            var middle = (low + high + 1) >> 1;
            if (_messages[middle].Top <= offset)
                low = middle;
            else
                high = middle - 1;
        }

        return low;
    }

    private void Virtualize()
    {
        for (var column = 0; column < Scenario.Columns; column++)
        {
            for (var i = _oldFirst[column]; i < _oldEnd[column]; i++)
            {
                if (_messages[i].Realized && !IsVisible(i))
                    Unrealize(_messages[i]);
            }
        }

        for (var column = 0; column < Scenario.Columns; column++)
        {
            for (var i = _newFirst[column]; i < _newEnd[column]; i++)
            {
                if (!_messages[i].Realized)
                    Realize(_messages[i]);
            }

            _oldFirst[column] = _newFirst[column];
            _oldEnd[column] = _newEnd[column];
        }
    }

    private bool IsVisible(int index)
    {
        for (var column = 0; column < Scenario.Columns; column++)
        {
            if (index >= _newFirst[column] && index < _newEnd[column])
                return true;
        }

        return false;
    }

    private void Realize(MessageElement message)
    {
        var width = 0f;
        foreach (var line in message.Lines)
        {
            var count = _shaper.Shape(line.Text, _glyphs, _x, out var lineWidth);
            var run = _builder.AllocatePositionedRun(_font, count);
            run.SetGlyphs(_glyphs.AsSpan(0, count));
            for (var k = 0; k < count; k++)
                _positions[k] = new SKPoint(_x[k], 0);
            run.SetPositions(_positions.AsSpan(0, count));

            line.Blob = _builder.Build();
            line.Width = lineWidth;
            width = MathF.Max(width, lineWidth);
        }

        message.TextWidth = MathF.Ceiling(width);
        message.Realized = true;
    }

    private static void Unrealize(MessageElement message)
    {
        foreach (var line in message.Lines)
        {
            line.Blob?.Dispose();
            line.Blob = null;
        }

        message.Realized = false;
    }

    private void Barrier(GpuWindow window, int slot, D3D12_RESOURCE_STATES before, D3D12_RESOURCE_STATES after)
    {
        var allocator = _allocators[slot];
        var list = _lists[slot];
        Check(allocator->Reset());
        Check(list->Reset(allocator, null));
        var barrier = new D3D12_RESOURCE_BARRIER { Type = D3D12_RESOURCE_BARRIER_TYPE_TRANSITION };
        barrier.Anonymous.Transition.pResource = window.BackBuffer;
        barrier.Anonymous.Transition.Subresource = D3D12.D3D12_RESOURCE_BARRIER_ALL_SUBRESOURCES;
        barrier.Anonymous.Transition.StateBefore = before;
        barrier.Anonymous.Transition.StateAfter = after;
        list->ResourceBarrier(1, &barrier);
        if (slot % 2 == 0)
            window.TimestampBegin(list);
        else
            window.TimestampEnd(list);
        Check(list->Close());
        var lists = (ID3D12CommandList*)list;
        window.Queue->ExecuteCommandLists(1, &lists);
    }
}
