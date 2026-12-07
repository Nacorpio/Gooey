using System.Net;
using System.Text;
using System.Text.Json;
using Gooey.Ai;
using Gooey.Ai.OpenRouter;

/// <summary>Tests streamed replies of the OpenRouter provider against recorded streams, so no network or key is needed.</summary>
public sealed class OpenRouterStreamingTests
{
    /// <summary>A recorded stream with keep-alive comments, text, usage in a last chunk that has choices, and the end marker.</summary>
    private const string TextStream = """
        : OPENROUTER PROCESSING

        data: {"id":"gen-1","object":"chat.completion.chunk","model":"openai/gpt-4o-mini","choices":[{"index":0,"delta":{"role":"assistant","content":"Hel"},"finish_reason":null}]}

        : OPENROUTER PROCESSING

        data: {"id":"gen-1","choices":[{"index":0,"delta":{"content":"lo \"wörld\"\n"},"finish_reason":null}]}

        data: {"id":"gen-1","choices":[{"index":0,"delta":{"content":""},"finish_reason":"stop","native_finish_reason":"stop"}]}

        data: {"id":"gen-1","choices":[{"index":0,"delta":{"content":""},"finish_reason":"stop"}],"usage":{"prompt_tokens":12,"completion_tokens":5,"total_tokens":17,"prompt_tokens_details":{"cached_tokens":8},"completion_tokens_details":{"reasoning_tokens":2},"cost":0.000123}}

        data: [DONE]

        """;

    /// <summary>The events of <see cref="TextStream"/>, joined with a bar.</summary>
    private const string TextStreamEvents = "text:Hel|text:lo \"wörld\"\n|usage:12/5/8/2/0.000123|completed:Stop";

    /// <summary>Creates a request for a model with one user message.</summary>
    private static AiChatRequest Request() => new("openai/gpt-4o-mini", [AiChatMessage.User("Hello")]);

    /// <summary>Creates a provider whose HTTP client answers with <paramref name="response"/>.</summary>
    private static OpenRouterProvider Provider(Func<HttpResponseMessage> response, List<string>? bodies = null)
    {
        var credentials = new FakeCredentials();
        return new OpenRouterProvider(new HttpClient(new StreamHandler(response, bodies)), credentials);
    }

    /// <summary>Creates an OK response that streams <paramref name="text"/>.</summary>
    private static HttpResponseMessage Ok(string text, int? chunkSize = null)
        => new(HttpStatusCode.OK) { Content = new StreamContent(new TrackingStream(Encoding.UTF8.GetBytes(text.Replace("\r\n", "\n", StringComparison.Ordinal)), chunkSize)) };

    /// <summary>Reads a whole stream and describes each event as one line.</summary>
    private static async Task<List<string>> Collect(IAsyncEnumerable<AiStreamEvent> events)
    {
        var lines = new List<string>();
        await foreach (var item in events)
            lines.Add(Describe(item));

        return lines;
    }

    /// <summary>Describes an event as text.</summary>
    private static string Describe(AiStreamEvent item) => item switch
    {
        AiTextDelta text => "text:" + text.Text.ToString(),
        AiReasoningDelta reasoning => "reasoning:" + reasoning.Text.ToString(),
        AiToolCallDelta call => $"tool:{call.Index}:{call.Id}:{call.Name}:{call.Arguments}",
        AiUsage usage => $"usage:{usage.InputTokens}/{usage.OutputTokens}/{usage.CachedTokens}/{usage.ReasoningTokens}/{usage.Cost}",
        AiCompleted done => "completed:" + done.FinishReason,
        AiFailed failed => $"failed:{failed.Error.Kind}:{failed.Error.Message}",
        null => "none",
    };

    /// <summary>Checks the events of a plain reply, with comments, an escaped text and the usage at the end.</summary>
    [Test]
    public async Task A_text_stream_yields_deltas_then_the_usage_then_completed()
    {
        var events = await Collect(Provider(static () => Ok(TextStream)).StreamAsync(Request()));

        await Assert.That(string.Join("|", events)).IsEqualTo(TextStreamEvents);
    }

    /// <summary>Checks that the request body asks OpenRouter to stream.</summary>
    [Test]
    public async Task The_request_asks_for_a_stream()
    {
        var bodies = new List<string>();

        await Collect(Provider(() => Ok(TextStream), bodies).StreamAsync(Request()));

        using var body = JsonDocument.Parse(bodies.Single());
        await Assert.That(body.RootElement.GetProperty("stream").GetBoolean()).IsTrue();
    }

    /// <summary>Checks that the same events come out when the bytes arrive one at a time and with Windows line endings.</summary>
    [Test]
    public async Task Bytes_that_arrive_one_at_a_time_and_with_carriage_returns_give_the_same_events()
    {
        var crlf = TextStream.Replace("\n", "\r\n", StringComparison.Ordinal);
        var provider = Provider(() => new(HttpStatusCode.OK) { Content = new StreamContent(new TrackingStream(Encoding.UTF8.GetBytes(crlf), 1)) });

        var events = await Collect(provider.StreamAsync(Request()));

        await Assert.That(string.Join("|", events)).IsEqualTo(TextStreamEvents);
    }

    /// <summary>Checks reasoning deltas.</summary>
    [Test]
    public async Task Reasoning_deltas_are_their_own_events()
    {
        var stream = """
            data: {"choices":[{"delta":{"role":"assistant","content":"","reasoning":"Let me think."},"finish_reason":null}]}

            data: {"choices":[{"delta":{"content":"42"},"finish_reason":null}]}

            data: {"choices":[{"delta":{"content":""},"finish_reason":"stop"}]}

            data: [DONE]

            """;

        var events = await Collect(Provider(() => Ok(stream)).StreamAsync(Request()));

        await Assert.That(string.Join("|", events)).IsEqualTo("reasoning:Let me think.|text:42|completed:Stop");
    }

    /// <summary>Checks tool call deltas, which carry the identifier and name only in the first piece.</summary>
    [Test]
    public async Task Tool_call_deltas_carry_the_pieces_of_a_call()
    {
        var stream = """
            data: {"choices":[{"delta":{"role":"assistant","content":null,"tool_calls":[{"index":0,"id":"call_1","type":"function","function":{"name":"edit.undo","arguments":""}}]},"finish_reason":null}]}

            data: {"choices":[{"delta":{"tool_calls":[{"index":0,"function":{"arguments":"{\"steps\""}}]},"finish_reason":null}]}

            data: {"choices":[{"delta":{"tool_calls":[{"index":0,"function":{"arguments":":2}"}}]},"finish_reason":null}]}

            data: {"choices":[{"delta":{"content":""},"finish_reason":"tool_calls"}]}

            data: [DONE]

            """;

        var events = await Collect(Provider(() => Ok(stream)).StreamAsync(Request()));

        await Assert.That(string.Join("|", events)).IsEqualTo("tool:0:call_1:edit.undo:|tool:0:::{\"steps\"|tool:0::::2}|completed:ToolCalls");
    }

    /// <summary>Checks an error that arrives in the middle of a stream, which keeps the status 200.</summary>
    [Test]
    public async Task An_error_in_the_middle_of_a_stream_ends_it_with_a_failed_event()
    {
        var stream = """
            data: {"choices":[{"delta":{"content":"Par"},"finish_reason":null}]}

            data: {"id":"gen-1","error":{"code":502,"message":"Upstream failed","metadata":{"error_type":"provider_unavailable"}},"choices":[{"index":0,"delta":{"content":""},"finish_reason":"error"}]}

            data: {"choices":[{"delta":{"content":"never seen"},"finish_reason":null}]}

            """;

        var events = await Collect(Provider(() => Ok(stream)).StreamAsync(Request()));

        await Assert.That(string.Join("|", events)).IsEqualTo("text:Par|failed:ProviderUnavailable:Upstream failed");
    }

    /// <summary>Checks an error body that is not a stream at all but still answers 200.</summary>
    [Test]
    public async Task An_error_body_inside_a_200_response_is_a_failed_event()
    {
        var events = await Collect(Provider(() => Ok("""{"error":{"code":429,"message":"Slow down"}}""")).StreamAsync(Request()));

        await Assert.That(string.Join("|", events)).IsEqualTo("failed:RateLimited:Slow down");
    }

    /// <summary>Checks the two ways a stream can end without its end marker.</summary>
    [Test]
    public async Task A_stream_that_ends_early_fails_unless_the_model_had_finished()
    {
        var cut = """
            data: {"choices":[{"delta":{"content":"Hi"},"finish_reason":null}]}

            """;
        var finished = """
            data: {"choices":[{"delta":{"content":"Hi"},"finish_reason":"length"}]}
            """;

        var cutEvents = await Collect(Provider(() => Ok(cut)).StreamAsync(Request()));
        var finishedEvents = await Collect(Provider(() => Ok(finished)).StreamAsync(Request()));

        await Assert.That(string.Join("|", cutEvents)).IsEqualTo("text:Hi|failed:ProviderUnavailable:The stream ended before the model finished.");
        await Assert.That(string.Join("|", finishedEvents)).IsEqualTo("text:Hi|completed:Length");
    }

    /// <summary>Checks that a chunk that is not JSON ends the stream with a failure.</summary>
    [Test]
    public async Task A_chunk_that_is_not_json_ends_the_stream_with_a_failed_event()
    {
        var events = await Collect(Provider(() => Ok("data: {not json\n\n")).StreamAsync(Request()));

        await Assert.That(events.Count).IsEqualTo(1);
        await Assert.That(events[0].StartsWith("failed:Unknown:", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Checks that a number of the wrong kind ends the stream with a failure instead of an exception.</summary>
    [Test]
    public async Task A_number_of_the_wrong_kind_ends_the_stream_with_a_failed_event()
    {
        var stream = """data: {"choices":[{"delta":{"tool_calls":[{"index":1.5,"id":"c"}]},"finish_reason":null}]}""" + "\n\n";

        var events = await Collect(Provider(() => Ok(stream)).StreamAsync(Request()));

        await Assert.That(events.Count).IsEqualTo(1);
        await Assert.That(events[0].StartsWith("failed:Unknown:", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Checks that an error status before the stream starts is thrown and not streamed.</summary>
    [Test]
    public async Task An_error_status_before_the_stream_starts_throws()
    {
        var provider = Provider(() => new(HttpStatusCode.Unauthorized) { Content = new StringContent("""{"error":{"code":401,"message":"No auth"}}""") });

        var exception = await Assert.ThrowsAsync<AiException>(async () => await Collect(provider.StreamAsync(Request())));

        await Assert.That(exception!.Error.Kind).IsEqualTo(AiErrorKind.Authentication);
    }

    /// <summary>Checks a text that is longer than the buffers, which makes both of them grow.</summary>
    [Test]
    public async Task A_line_longer_than_the_buffers_is_read_whole()
    {
        var text = new string('x', 40_000);
        var stream = $$"""
            data: {"choices":[{"delta":{"content":"{{text}}"},"finish_reason":null}]}

            data: {"choices":[{"delta":{"content":""},"finish_reason":"stop"}]}

            data: [DONE]

            """;

        var events = await Collect(Provider(() => Ok(stream, 1000)).StreamAsync(Request()));

        await Assert.That(events[0]).IsEqualTo("text:" + text);
        await Assert.That(events[1]).IsEqualTo("completed:Stop");
    }

    /// <summary>Checks that cancelling the enumeration closes the connection.</summary>
    [Test]
    public async Task Cancelling_the_enumeration_closes_the_connection()
    {
        using var cancellation = new CancellationTokenSource();
        var tracking = new TrackingStream(Encoding.UTF8.GetBytes(TextStream), null);
        var provider = Provider(() => new(HttpStatusCode.OK) { Content = new StreamContent(tracking) });

        var read = 0;
        await Assert.ThrowsAsync<OperationCanceledException>(async () =>
        {
            await foreach (var item in provider.StreamAsync(Request(), cancellation.Token))
            {
                read++;
                await cancellation.CancelAsync();
            }
        });

        await Assert.That(read).IsEqualTo(1);
        await Assert.That(tracking.Disposed).IsTrue();
    }

    /// <summary>Checks that leaving the loop early closes the connection.</summary>
    [Test]
    public async Task Leaving_the_loop_early_closes_the_connection()
    {
        var tracking = new TrackingStream(Encoding.UTF8.GetBytes(TextStream), null);
        var provider = Provider(() => new(HttpStatusCode.OK) { Content = new StreamContent(tracking) });

        await foreach (var item in provider.StreamAsync(Request()))
            break;

        await Assert.That(tracking.Disposed).IsTrue();
    }

    /// <summary>Checks that the provider is found in the registry by its streaming capability.</summary>
    [Test]
    public async Task The_registry_finds_the_provider_by_its_streaming_capability()
    {
        var registry = new AiProviderRegistry();
        registry.Register(Provider(static () => Ok(TextStream)));

        var streaming = registry.Get<IAiStreamingProvider>("openrouter");

        await Assert.That(streaming.Id).IsEqualTo("openrouter");
    }

    /// <summary>Checks that parsing allocates nothing for each event once the stream is running.</summary>
    [Test]
    public async Task Parsing_allocates_nothing_per_event_in_steady_state()
    {
        // A Debug build turns every async method into a class, which allocates per call; CI tests the Release build.
        var optimized = typeof(OpenRouterProvider).Assembly.GetCustomAttributes(typeof(System.Diagnostics.DebuggableAttribute), false)
            is not [System.Diagnostics.DebuggableAttribute { IsJITOptimizerDisabled: true }];
        Skip.Unless(optimized, "The library is a Debug build, whose async methods allocate.");

        const int Warm = 500;
        const int Measured = 5000;
        var chunk = """
            data: {"id":"gen-1","choices":[{"index":0,"delta":{"role":"assistant","content":"some text \u00f6 here"},"finish_reason":null}]}

            : OPENROUTER PROCESSING

            data: {"id":"gen-1","choices":[{"index":0,"delta":{"reasoning":"thinking about it"},"finish_reason":null}]}

            data: {"id":"gen-1","choices":[{"index":0,"delta":{"tool_calls":[{"index":0,"id":"call_1","function":{"name":"edit.undo","arguments":"{\"steps\":2}"}}]},"finish_reason":null}]}


            """;
        var builder = new StringBuilder();
        for (var i = 0; i < Warm + Measured + 100; i++)
            builder.Append(chunk);

        builder.Append("data: [DONE]\n\n");
        var bytes = Encoding.UTF8.GetBytes(builder.ToString());

        var best = long.MaxValue;
        for (var round = 0; round < 5; round++)
        {
            var provider = Provider(() => new(HttpStatusCode.OK) { Content = new StreamContent(new MemoryStream(bytes)) });
            var count = 0;
            long before = 0;
            long after = 0;
            await foreach (var item in provider.StreamAsync(Request()))
            {
                count++;
                if (count == Warm)
                    before = GC.GetAllocatedBytesForCurrentThread();

                if (count == Warm + Measured)
                {
                    after = GC.GetAllocatedBytesForCurrentThread();
                    break;
                }
            }

            best = Math.Min(best, after - before);
        }

        await Assert.That(best).IsEqualTo(0L);
    }

    /// <summary>A Credential Source with one fixed key.</summary>
    private sealed class FakeCredentials : ICredentialSource
    {
        /// <inheritdoc/>
        public ValueTask<AiApiKey?> GetKeyAsync(string providerId, CancellationToken cancellationToken = default) => ValueTask.FromResult<AiApiKey?>(new AiApiKey("sk-or-v1-test"));
    }

    /// <summary>An HTTP handler that answers with a prepared response and records the request bodies.</summary>
    private sealed class StreamHandler(Func<HttpResponseMessage> response, List<string>? bodies) : HttpMessageHandler
    {
        /// <inheritdoc/>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (bodies is not null && request.Content is not null)
                bodies.Add(await request.Content.ReadAsStringAsync(cancellationToken));

            return response();
        }
    }

    /// <summary>A stream over bytes that hands out at most a chunk at a time and records that it was disposed.</summary>
    private sealed class TrackingStream(byte[] bytes, int? chunkSize) : Stream
    {
        /// <summary>The position of the next byte to read.</summary>
        private int _position;

        /// <summary>Gets whether the stream was disposed, which is what closing the connection does.</summary>
        public bool Disposed { get; private set; }

        /// <inheritdoc/>
        public override bool CanRead => true;

        /// <inheritdoc/>
        public override bool CanSeek => false;

        /// <inheritdoc/>
        public override bool CanWrite => false;

        /// <inheritdoc/>
        public override long Length => throw new NotSupportedException();

        /// <inheritdoc/>
        public override long Position
        {
            get => _position;
            set => throw new NotSupportedException();
        }

        /// <inheritdoc/>
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var count = Math.Min(Math.Min(buffer.Length, bytes.Length - _position), chunkSize ?? int.MaxValue);
            bytes.AsMemory(_position, count).CopyTo(buffer);
            _position += count;
            return ValueTask.FromResult(count);
        }

        /// <inheritdoc/>
        public override int Read(byte[] buffer, int offset, int count) => ReadAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();

        /// <inheritdoc/>
        public override void Flush()
        {
        }

        /// <inheritdoc/>
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        /// <inheritdoc/>
        public override void SetLength(long value) => throw new NotSupportedException();

        /// <inheritdoc/>
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            Disposed = true;
            base.Dispose(disposing);
        }
    }
}
