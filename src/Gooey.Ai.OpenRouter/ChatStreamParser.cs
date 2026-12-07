using System.Buffers;
using System.Net;
using System.Text.Json;

namespace Gooey.Ai.OpenRouter;

/// <summary>Reads the server-sent events of a streamed chat completion and turns them into <see cref="AiStreamEvent"/> values without allocating per event.</summary>
/// <remarks>
/// <para>It reads bytes into one buffer, finds lines, and parses each JSON chunk with <see cref="Utf8JsonReader"/>. Text is copied into one reusable character buffer, so a delta points into that buffer until the next call to <see cref="MoveNextAsync"/>.</para>
/// <para>Each <c>data:</c> line is one chunk. A chunk that spans several lines, which OpenRouter does not send, is not joined.</para>
/// <para>It skips comment lines, which OpenRouter sends as keep-alives. It treats a line that starts with <c>{</c> as a chunk too, because a failed request can answer 200 with a plain JSON error body. The usage arrives in a last chunk that has choices, so usage and finish reason are held back and sent as the last two events.</para>
/// </remarks>
internal sealed class ChatStreamParser : IDisposable
{
    /// <summary>The size of the buffer for bytes, in bytes. It doubles for a line that does not fit.</summary>
    private const int InitialBufferSize = 16 * 1024;

    /// <summary>The longest line that is accepted, in bytes, so a server that never ends a line cannot use all memory.</summary>
    private const int MaxLineSize = 8 * 1024 * 1024;

    /// <summary>The size of the buffer for text, in characters. It is replaced by a larger one for a chunk that does not fit.</summary>
    private const int InitialCharCount = 4 * 1024;

    /// <summary>The stream of bytes to read.</summary>
    private readonly Stream _stream;

    /// <summary>The events that are parsed and not yet returned.</summary>
    private AiStreamEvent[] _pending = new AiStreamEvent[8];

    /// <summary>The number of events in <see cref="_pending"/>.</summary>
    private int _count;

    /// <summary>The index of the next event of <see cref="_pending"/> to return.</summary>
    private int _head;

    /// <summary>The bytes that were read and not yet consumed.</summary>
    private byte[] _buffer = ArrayPool<byte>.Shared.Rent(InitialBufferSize);

    /// <summary>The index of the first unconsumed byte of <see cref="_buffer"/>.</summary>
    private int _start;

    /// <summary>The index after the last byte of <see cref="_buffer"/> that was read.</summary>
    private int _end;

    /// <summary>The text of the deltas of the current chunk.</summary>
    private char[] _chars = new char[InitialCharCount];

    /// <summary>The number of characters of <see cref="_chars"/> in use.</summary>
    private int _charsUsed;

    /// <summary>Whether the stream of bytes has ended.</summary>
    private bool _eof;

    /// <summary>Whether the last event is queued, so no more events are produced.</summary>
    private bool _stopped;

    /// <summary>Whether the usage of the request was seen.</summary>
    private bool _hasUsage;

    /// <summary>The usage that was seen.</summary>
    private AiUsage _usage;

    /// <summary>The finish reason that was seen, or <see langword="null"/>.</summary>
    private AiFinishReason? _finishReason;

    /// <summary>Creates a parser that reads <paramref name="stream"/>.</summary>
    /// <param name="stream">The body of the response.</param>
    public ChatStreamParser(Stream stream) => _stream = stream;

    /// <summary>Gets the event that <see cref="MoveNextAsync"/> moved to.</summary>
    public AiStreamEvent Current { get; private set; }

    /// <summary>Moves to the next event.</summary>
    /// <param name="cancellationToken">A token that cancels the read.</param>
    /// <returns><see langword="true"/> when there is an event, and <see langword="false"/> when the stream is over.</returns>
    public async ValueTask<bool> MoveNextAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (_head < _count)
            {
                Current = _pending[_head++];
                return true;
            }

            _head = _count = 0;

            if (_stopped)
                return false;

            if (TryTakeLine(out var start, out var length))
            {
                HandleLine(_buffer.AsSpan(start, length));
                continue;
            }

            if (_eof)
            {
                Finish(sawDone: false);
                continue;
            }

            await FillAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Returns the byte buffer to the pool.</summary>
    public void Dispose()
    {
        var buffer = _buffer;
        _buffer = [];
        if (buffer.Length > 0)
            ArrayPool<byte>.Shared.Return(buffer);
    }

    /// <summary>Takes the next complete line from the buffer.</summary>
    /// <param name="start">The index of the first byte of the line, without its line ending.</param>
    /// <param name="length">The length of the line, without its line ending.</param>
    /// <returns><see langword="true"/> when there is a line. The last line of a stream may have no line ending.</returns>
    private bool TryTakeLine(out int start, out int length)
    {
        var newline = _buffer.AsSpan(_start, _end - _start).IndexOf((byte)'\n');
        if (newline < 0)
        {
            start = length = 0;
            if (!_eof || _start == _end)
                return false;

            newline = _end - _start;
        }

        start = _start;
        length = newline;
        _start += newline + 1;
        if (_start > _end)
            _start = _end;

        if (length > 0 && _buffer[start + length - 1] == (byte)'\r')
            length--;

        return true;
    }

    /// <summary>Reads more bytes into the buffer.</summary>
    /// <param name="cancellationToken">A token that cancels the read.</param>
    private async ValueTask FillAsync(CancellationToken cancellationToken)
    {
        if (_start == _end)
        {
            _start = _end = 0;
        }
        else if (_end == _buffer.Length)
        {
            var remaining = _end - _start;
            if (_start > 0)
            {
                Buffer.BlockCopy(_buffer, _start, _buffer, 0, remaining);
            }
            else
            {
                if (_buffer.Length >= MaxLineSize)
                {
                    Fail(new AiError(AiErrorKind.Unknown, "OpenRouter sent a line that is too long."));
                    return;
                }

                var larger = ArrayPool<byte>.Shared.Rent(_buffer.Length * 2);
                Buffer.BlockCopy(_buffer, 0, larger, 0, remaining);
                ArrayPool<byte>.Shared.Return(_buffer);
                _buffer = larger;
            }

            _start = 0;
            _end = remaining;
        }

        try
        {
            var read = await _stream.ReadAsync(_buffer.AsMemory(_end), cancellationToken).ConfigureAwait(false);
            if (read == 0)
                _eof = true;

            _end += read;
        }
        catch (Exception exception) when (exception is IOException or HttpRequestException)
        {
            Fail(new AiError(AiErrorKind.ProviderUnavailable, "The stream of OpenRouter was cut off."));
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            Fail(new AiError(AiErrorKind.Timeout, "OpenRouter did not answer in time."));
        }
    }

    /// <summary>Handles one line of the stream.</summary>
    /// <param name="line">The line, without its line ending.</param>
    private void HandleLine(ReadOnlySpan<byte> line)
    {
        if (line.IsEmpty || line[0] == (byte)':')
            return;

        if (line.StartsWith("data:"u8))
        {
            var payload = line[5..];
            if (!payload.IsEmpty && payload[0] == (byte)' ')
                payload = payload[1..];

            if (payload.SequenceEqual("[DONE]"u8))
                Finish(sawDone: true);
            else
                ParseChunk(payload);
        }
        else if (line[0] == (byte)'{')
        {
            ParseChunk(line);
        }
    }

    /// <summary>Queues the usage and the end of a stream that is over.</summary>
    /// <param name="sawDone">Whether the stream said <c>[DONE]</c>, as opposed to just ending.</param>
    private void Finish(bool sawDone)
    {
        if (_stopped)
            return;

        if (_finishReason is null && !sawDone)
        {
            Fail(new AiError(AiErrorKind.ProviderUnavailable, "The stream ended before the model finished."));
            return;
        }

        if (_hasUsage)
            Enqueue(new AiStreamEvent(_usage));

        Enqueue(new AiStreamEvent(new AiCompleted(_finishReason ?? AiFinishReason.Unknown)));
        _stopped = true;
    }

    /// <summary>Queues the failure that ends the stream.</summary>
    /// <param name="error">What went wrong.</param>
    private void Fail(AiError error)
    {
        if (_stopped)
            return;

        Enqueue(new AiStreamEvent(new AiFailed(error)));
        _stopped = true;
    }

    /// <summary>Adds an event to the events that wait to be returned.</summary>
    /// <param name="item">The event.</param>
    private void Enqueue(in AiStreamEvent item)
    {
        if (_count == _pending.Length)
            Array.Resize(ref _pending, _count * 2);

        _pending[_count++] = item;
    }

    /// <summary>Parses one JSON chunk and queues its events.</summary>
    /// <param name="json">The UTF-8 JSON text of the chunk.</param>
    private void ParseChunk(ReadOnlySpan<byte> json)
    {
        _charsUsed = 0;

        try
        {
            var reader = new Utf8JsonReader(json);
            if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
            {
                Fail(new AiError(AiErrorKind.Unknown, "OpenRouter sent a chunk that is not valid."));
                return;
            }

            while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName && !_stopped)
            {
                if (reader.ValueTextEquals("choices"u8))
                {
                    reader.Read();
                    ReadChoices(ref reader);
                }
                else if (reader.ValueTextEquals("usage"u8))
                {
                    reader.Read();
                    ReadUsage(ref reader);
                }
                else if (reader.ValueTextEquals("error"u8))
                {
                    reader.Read();
                    ReadError(ref reader);
                }
                else
                {
                    reader.Read();
                    reader.Skip();
                }
            }
        }
        catch (Exception exception) when (exception is JsonException or FormatException or InvalidOperationException)
        {
            Fail(new AiError(AiErrorKind.Unknown, "OpenRouter sent a chunk that is not valid."));
        }
    }

    /// <summary>Reads the <c>choices</c> array, of which only the first choice is used.</summary>
    /// <param name="reader">The reader, at the value of the property.</param>
    private void ReadChoices(ref Utf8JsonReader reader)
    {
        if (reader.TokenType != JsonTokenType.StartArray)
            return;

        var first = true;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            if (first && reader.TokenType == JsonTokenType.StartObject)
            {
                first = false;
                ReadChoice(ref reader);
            }
            else
            {
                reader.Skip();
            }
        }
    }

    /// <summary>Reads one choice.</summary>
    /// <param name="reader">The reader, at the start of the choice.</param>
    private void ReadChoice(ref Utf8JsonReader reader)
    {
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            if (reader.ValueTextEquals("delta"u8))
            {
                reader.Read();
                ReadDelta(ref reader);
            }
            else if (reader.ValueTextEquals("finish_reason"u8))
            {
                reader.Read();
                if (reader.TokenType == JsonTokenType.String)
                    _finishReason = ReadFinishReason(ref reader);
            }
            else
            {
                reader.Read();
                reader.Skip();
            }
        }
    }

    /// <summary>Reads a finish reason.</summary>
    /// <param name="reader">The reader, at the string.</param>
    /// <returns>The finish reason.</returns>
    private static AiFinishReason ReadFinishReason(ref Utf8JsonReader reader)
    {
        if (reader.ValueTextEquals("stop"u8))
            return AiFinishReason.Stop;

        if (reader.ValueTextEquals("length"u8))
            return AiFinishReason.Length;

        if (reader.ValueTextEquals("tool_calls"u8))
            return AiFinishReason.ToolCalls;

        if (reader.ValueTextEquals("content_filter"u8))
            return AiFinishReason.ContentFilter;

        return reader.ValueTextEquals("error"u8) ? AiFinishReason.Error : AiFinishReason.Unknown;
    }

    /// <summary>Reads the <c>delta</c> of a choice and queues its text, reasoning and tool calls.</summary>
    /// <param name="reader">The reader, at the value of the property.</param>
    private void ReadDelta(ref Utf8JsonReader reader)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
            return;

        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            if (reader.ValueTextEquals("content"u8))
            {
                reader.Read();
                if (reader.TokenType == JsonTokenType.String && CopyText(ref reader) is { Length: > 0 } text)
                    Enqueue(new AiStreamEvent(new AiTextDelta(text)));
            }
            else if (reader.ValueTextEquals("reasoning"u8))
            {
                reader.Read();
                if (reader.TokenType == JsonTokenType.String && CopyText(ref reader) is { Length: > 0 } text)
                    Enqueue(new AiStreamEvent(new AiReasoningDelta(text)));
            }
            else if (reader.ValueTextEquals("tool_calls"u8))
            {
                reader.Read();
                ReadToolCalls(ref reader);
            }
            else
            {
                reader.Read();
                reader.Skip();
            }
        }
    }

    /// <summary>Reads the <c>tool_calls</c> of a delta and queues one event for each piece.</summary>
    /// <param name="reader">The reader, at the value of the property.</param>
    private void ReadToolCalls(ref Utf8JsonReader reader)
    {
        if (reader.TokenType != JsonTokenType.StartArray)
            return;

        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            if (reader.TokenType != JsonTokenType.StartObject)
            {
                reader.Skip();
                continue;
            }

            var index = 0;
            ReadOnlyMemory<char> id = default, name = default, arguments = default;
            while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
            {
                if (reader.ValueTextEquals("index"u8))
                {
                    reader.Read();
                    index = reader.GetInt32();
                }
                else if (reader.ValueTextEquals("id"u8))
                {
                    reader.Read();
                    if (reader.TokenType == JsonTokenType.String)
                        id = CopyText(ref reader);
                }
                else if (reader.ValueTextEquals("function"u8))
                {
                    reader.Read();
                    ReadFunction(ref reader, ref name, ref arguments);
                }
                else
                {
                    reader.Read();
                    reader.Skip();
                }
            }

            Enqueue(new AiStreamEvent(new AiToolCallDelta(index, id, name, arguments)));
        }
    }

    /// <summary>Reads the <c>function</c> of a tool call.</summary>
    /// <param name="reader">The reader, at the value of the property.</param>
    /// <param name="name">The name of the tool, which stays empty when the piece has none.</param>
    /// <param name="arguments">The piece of the arguments, which stays empty when the piece has none.</param>
    private void ReadFunction(ref Utf8JsonReader reader, ref ReadOnlyMemory<char> name, ref ReadOnlyMemory<char> arguments)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
            return;

        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            if (reader.ValueTextEquals("name"u8))
            {
                reader.Read();
                if (reader.TokenType == JsonTokenType.String)
                    name = CopyText(ref reader);
            }
            else if (reader.ValueTextEquals("arguments"u8))
            {
                reader.Read();
                if (reader.TokenType == JsonTokenType.String)
                    arguments = CopyText(ref reader);
            }
            else
            {
                reader.Read();
                reader.Skip();
            }
        }
    }

    /// <summary>Reads the <c>usage</c> object and keeps it for the end of the stream.</summary>
    /// <param name="reader">The reader, at the value of the property.</param>
    private void ReadUsage(ref Utf8JsonReader reader)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
            return;

        int input = 0, output = 0, cached = 0, reasoning = 0;
        decimal? cost = null;
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            if (reader.ValueTextEquals("prompt_tokens"u8))
            {
                reader.Read();
                input = ReadInt(ref reader);
            }
            else if (reader.ValueTextEquals("completion_tokens"u8))
            {
                reader.Read();
                output = ReadInt(ref reader);
            }
            else if (reader.ValueTextEquals("cost"u8))
            {
                reader.Read();
                if (reader.TokenType == JsonTokenType.Number)
                    cost = reader.GetDecimal();
            }
            else if (reader.ValueTextEquals("prompt_tokens_details"u8))
            {
                reader.Read();
                cached = ReadDetail(ref reader, "cached_tokens"u8);
            }
            else if (reader.ValueTextEquals("completion_tokens_details"u8))
            {
                reader.Read();
                reasoning = ReadDetail(ref reader, "reasoning_tokens"u8);
            }
            else
            {
                reader.Read();
                reader.Skip();
            }
        }

        _usage = new AiUsage(input, output, cached, reasoning, cost);
        _hasUsage = true;
    }

    /// <summary>Reads a number that may be <c>null</c>.</summary>
    /// <param name="reader">The reader, at the value.</param>
    /// <returns>The number, or 0 when the value is not a number.</returns>
    private static int ReadInt(ref Utf8JsonReader reader) => reader.TokenType == JsonTokenType.Number ? reader.GetInt32() : 0;

    /// <summary>Reads one number out of a details object.</summary>
    /// <param name="reader">The reader, at the value of the property.</param>
    /// <param name="name">The name of the property to read.</param>
    /// <returns>The number, or 0 when it is missing.</returns>
    private static int ReadDetail(ref Utf8JsonReader reader, ReadOnlySpan<byte> name)
    {
        var result = 0;
        if (reader.TokenType != JsonTokenType.StartObject)
            return result;

        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            var wanted = reader.ValueTextEquals(name);
            reader.Read();
            if (wanted)
                result = ReadInt(ref reader);
            else
                reader.Skip();
        }

        return result;
    }

    /// <summary>Reads the <c>error</c> object and queues the failure it describes.</summary>
    /// <param name="reader">The reader, at the value of the property.</param>
    private void ReadError(ref Utf8JsonReader reader)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
            return;

        var wire = JsonSerializer.Deserialize(ref reader, OpenRouterJsonContext.Default.WireError);
        Fail(OpenRouterProvider.MapError(HttpStatusCode.OK, wire, null));
    }

    /// <summary>Copies the string at the reader into the character buffer.</summary>
    /// <param name="reader">The reader, at a string.</param>
    /// <returns>The text, which stays valid until the next chunk is parsed.</returns>
    private ReadOnlyMemory<char> CopyText(ref Utf8JsonReader reader)
    {
        var most = reader.HasValueSequence ? checked((int)reader.ValueSequence.Length) : reader.ValueSpan.Length;
        if (_chars.Length - _charsUsed < most)
        {
            // The text already queued keeps pointing into the old array, which stays alive for as long as it is referenced.
            _chars = new char[Math.Max(_chars.Length * 2, most)];
            _charsUsed = 0;
        }

        var count = reader.CopyString(_chars.AsSpan(_charsUsed));
        var text = _chars.AsMemory(_charsUsed, count);
        _charsUsed += count;
        return text;
    }
}
