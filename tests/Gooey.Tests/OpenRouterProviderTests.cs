using System.Net;
using System.Text;
using System.Text.Json;
using Gooey.Ai;
using Gooey.Ai.OpenRouter;

/// <summary>Tests the OpenRouter provider against a fake HTTP handler with recorded bodies, so no network or key is needed.</summary>
public sealed class OpenRouterProviderTests
{
    /// <summary>The secret that no error or text output may contain.</summary>
    private const string Secret = "sk-or-v1-TEST-SECRET";

    /// <summary>A recorded reply with usage, cache, reasoning and cost.</summary>
    private const string Reply = """
        {"id":"gen-123","object":"chat.completion","created":1,"model":"openai/gpt-4o-mini","provider":"OpenAI",
         "choices":[{"index":0,"finish_reason":"stop","native_finish_reason":"stop","message":{"role":"assistant","content":"Hello there"}}],
         "usage":{"prompt_tokens":12,"completion_tokens":5,"total_tokens":17,
                  "prompt_tokens_details":{"cached_tokens":8},"completion_tokens_details":{"reasoning_tokens":2},"cost":0.000123}}
        """;

    /// <summary>Creates a request to a model with one user message.</summary>
    private static AiChatRequest Request(params IAiRequestOptions[] options) => new("openai/gpt-4o-mini", [AiChatMessage.System("Be brief."), AiChatMessage.User("Hello")])
    {
        MaxTokens = 50,
        Temperature = 0.5f,
        Options = options,
    };

    /// <summary>Creates a provider whose HTTP client answers with <paramref name="handler"/>.</summary>
    private static OpenRouterProvider Provider(FakeHandler handler, bool withKey = true, OpenRouterProviderOptions? options = null)
        => new(new HttpClient(handler), new FakeCredentials(withKey ? new AiApiKey(Secret) : null), options);

    /// <summary>Checks the method, address, Bearer key and the body of a plain request.</summary>
    [Test]
    public async Task A_chat_request_is_posted_to_chat_completions_with_a_bearer_key_and_the_messages()
    {
        var handler = new FakeHandler(HttpStatusCode.OK, Reply);

        await Provider(handler).CompleteAsync(Request());

        using var body = JsonDocument.Parse(handler.Body!);
        var root = body.RootElement;
        await Assert.That(handler.Method).IsEqualTo("POST");
        await Assert.That(handler.Uri).IsEqualTo("https://openrouter.ai/api/v1/chat/completions");
        await Assert.That(handler.Authorization).IsEqualTo("Bearer " + Secret);
        await Assert.That(root.GetProperty("model").GetString()).IsEqualTo("openai/gpt-4o-mini");
        await Assert.That(root.GetProperty("max_tokens").GetInt32()).IsEqualTo(50);
        await Assert.That(root.GetProperty("messages")[0].GetProperty("role").GetString()).IsEqualTo("system");
        await Assert.That(root.GetProperty("messages")[1].GetProperty("content").GetString()).IsEqualTo("Hello");
        await Assert.That(root.TryGetProperty("provider", out _)).IsFalse();
        await Assert.That(root.TryGetProperty("models", out _)).IsFalse();
    }

    /// <summary>Checks the text, finish reason, model and id of a reply.</summary>
    [Test]
    public async Task The_reply_has_the_text_finish_reason_model_and_id()
    {
        var response = await Provider(new FakeHandler(HttpStatusCode.OK, Reply)).CompleteAsync(Request());

        await Assert.That(response.Text).IsEqualTo("Hello there");
        await Assert.That(response.FinishReason).IsEqualTo(AiFinishReason.Stop);
        await Assert.That(response.Model).IsEqualTo("openai/gpt-4o-mini");
        await Assert.That(response.Id).IsEqualTo("gen-123");
    }

    /// <summary>Checks the token counts and the cost of a reply.</summary>
    [Test]
    public async Task The_usage_has_input_output_cached_and_reasoning_tokens_and_the_cost()
    {
        var response = await Provider(new FakeHandler(HttpStatusCode.OK, Reply)).CompleteAsync(Request());

        await Assert.That(response.Usage.InputTokens).IsEqualTo(12);
        await Assert.That(response.Usage.OutputTokens).IsEqualTo(5);
        await Assert.That(response.Usage.CachedTokens).IsEqualTo(8);
        await Assert.That(response.Usage.ReasoningTokens).IsEqualTo(2);
        await Assert.That(response.Usage.Cost).IsEqualTo(0.000123m);
        await Assert.That(response.Usage.TotalTokens).IsEqualTo(17);
    }

    /// <summary>Checks that every finish reason of OpenRouter maps to its own value.</summary>
    [Test]
    [Arguments("length", AiFinishReason.Length)]
    [Arguments("tool_calls", AiFinishReason.ToolCalls)]
    [Arguments("content_filter", AiFinishReason.ContentFilter)]
    [Arguments("error", AiFinishReason.Error)]
    [Arguments("something_new", AiFinishReason.Unknown)]
    public async Task The_finish_reason_of_openrouter_is_mapped(string wire, AiFinishReason expected)
    {
        var body = """{"id":"g","model":"m","choices":[{"finish_reason":"WIRE","message":{"role":"assistant","content":null}}]}""".Replace("WIRE", wire, StringComparison.Ordinal);

        var response = await Provider(new FakeHandler(HttpStatusCode.OK, body)).CompleteAsync(Request());

        await Assert.That(response.FinishReason).IsEqualTo(expected);
        await Assert.That(response.Text).IsEqualTo("");
        await Assert.That(response.Usage.TotalTokens).IsEqualTo(0);
    }

    /// <summary>Checks that the OpenRouter options travel in the body.</summary>
    [Test]
    public async Task The_openrouter_options_travel_in_the_body()
    {
        var handler = new FakeHandler(HttpStatusCode.OK, Reply);
        var options = new OpenRouterOptions
        {
            FallbackModels = ["anthropic/claude-haiku-4.5"],
            ReasoningEffort = OpenRouterReasoningEffort.High,
            SessionId = "s-1",
            Routing = new() { Order = ["openai"], AllowFallbacks = false, RequireParameters = true, ZeroDataRetention = true, Sort = OpenRouterSort.Throughput },
        };

        await Provider(handler).CompleteAsync(Request(options));

        using var body = JsonDocument.Parse(handler.Body!);
        var root = body.RootElement;
        var provider = root.GetProperty("provider");
        await Assert.That(root.GetProperty("models")[0].GetString()).IsEqualTo("anthropic/claude-haiku-4.5");
        await Assert.That(root.GetProperty("reasoning").GetProperty("effort").GetString()).IsEqualTo("high");
        await Assert.That(root.GetProperty("session_id").GetString()).IsEqualTo("s-1");
        await Assert.That(provider.GetProperty("order")[0].GetString()).IsEqualTo("openai");
        await Assert.That(provider.GetProperty("allow_fallbacks").GetBoolean()).IsFalse();
        await Assert.That(provider.GetProperty("require_parameters").GetBoolean()).IsTrue();
        await Assert.That(provider.GetProperty("zdr").GetBoolean()).IsTrue();
        await Assert.That(provider.GetProperty("sort").GetString()).IsEqualTo("throughput");
        await Assert.That(provider.TryGetProperty("only", out _)).IsFalse();
    }

    /// <summary>Checks that a reply without usage has no tokens and no cost.</summary>
    [Test]
    public async Task A_reply_without_usage_has_no_tokens_and_no_cost()
    {
        var body = """{"id":"g","model":"m","choices":[{"finish_reason":"stop","message":{"role":"assistant","content":"Hi"}}]}""";

        var response = await Provider(new FakeHandler(HttpStatusCode.OK, body)).CompleteAsync(Request());

        await Assert.That(response.Usage.TotalTokens).IsEqualTo(0);
        await Assert.That(response.Usage.Cost).IsNull();
    }

    /// <summary>Checks that options of another provider are not sent.</summary>
    [Test]
    public async Task Options_of_another_provider_are_ignored()
    {
        var handler = new FakeHandler(HttpStatusCode.OK, Reply);

        await Provider(handler).CompleteAsync(Request(new OtherOptions()));

        using var body = JsonDocument.Parse(handler.Body!);
        var names = body.RootElement.EnumerateObject().Select(static p => p.Name).Order(StringComparer.Ordinal);
        await Assert.That(string.Join(",", names)).IsEqualTo("max_tokens,messages,model,temperature");
    }

    /// <summary>Checks the attribution headers and a different base address.</summary>
    [Test]
    public async Task The_provider_options_set_the_base_address_and_the_attribution_headers()
    {
        var handler = new FakeHandler(HttpStatusCode.OK, Reply);
        var options = new OpenRouterProviderOptions { BaseAddress = new("http://localhost:11434/v1/"), AppAddress = new("https://example.com/"), AppName = "Demo" };

        await Provider(handler, options: options).CompleteAsync(Request());

        await Assert.That(handler.Uri).IsEqualTo("http://localhost:11434/v1/chat/completions");
        await Assert.That(handler.Referer).IsEqualTo("https://example.com/");
        await Assert.That(handler.Title).IsEqualTo("Demo");
    }

    /// <summary>Checks that a missing key fails before any request is sent.</summary>
    [Test]
    public async Task A_missing_key_fails_with_authentication_and_sends_nothing()
    {
        var handler = new FakeHandler(HttpStatusCode.OK, Reply);

        var exception = await Assert.ThrowsAsync<AiException>(async () => await Provider(handler, withKey: false).CompleteAsync(Request()));

        await Assert.That(exception!.Error.Kind).IsEqualTo(AiErrorKind.Authentication);
        await Assert.That(handler.Calls).IsEqualTo(0);
    }

    /// <summary>Checks the mapping of HTTP statuses and error types to normalized kinds.</summary>
    [Test]
    [Arguments(401, """{"error":{"code":401,"message":"No auth"}}""", AiErrorKind.Authentication)]
    [Arguments(402, """{"error":{"code":402,"message":"Out of credits"}}""", AiErrorKind.QuotaExceeded)]
    [Arguments(403, """{"error":{"code":403,"message":"Not allowed"}}""", AiErrorKind.Authentication)]
    [Arguments(403, """{"error":{"code":403,"message":"Flagged","metadata":{"error_type":"content_policy_violation"}}}""", AiErrorKind.ContentBlocked)]
    [Arguments(400, """{"error":{"code":400,"message":"Bad"}}""", AiErrorKind.InvalidRequest)]
    [Arguments(400, """{"error":{"code":400,"message":"Too long","metadata":{"error_type":"context_length_exceeded"}}}""", AiErrorKind.ContextTooLong)]
    [Arguments(408, """{"error":{"code":408,"message":"Slow"}}""", AiErrorKind.Timeout)]
    [Arguments(429, """{"error":{"code":429,"message":"Slow down"}}""", AiErrorKind.RateLimited)]
    [Arguments(502, """{"error":{"code":502,"message":"Down"}}""", AiErrorKind.ProviderUnavailable)]
    [Arguments(503, "<html>not json</html>", AiErrorKind.ProviderUnavailable)]
    public async Task An_error_status_is_mapped_to_a_normalized_kind(int status, string body, AiErrorKind expected)
    {
        var handler = new FakeHandler((HttpStatusCode)status, body);

        var exception = await Assert.ThrowsAsync<AiException>(async () => await Provider(handler).CompleteAsync(Request()));

        await Assert.That(exception!.Error.Kind).IsEqualTo(expected);
        await Assert.That(exception.Error.ProviderCode).IsEqualTo(status.ToString());
    }

    /// <summary>Checks that the message of the provider and the retry delay reach the error.</summary>
    [Test]
    public async Task A_rate_limit_error_has_the_message_and_the_retry_delay()
    {
        var handler = new FakeHandler(HttpStatusCode.TooManyRequests, """{"error":{"code":429,"message":"Slow down"}}""") { RetryAfterSeconds = 7 };

        var exception = await Assert.ThrowsAsync<AiException>(async () => await Provider(handler).CompleteAsync(Request()));

        await Assert.That(exception!.Error.Message).IsEqualTo("Slow down");
        await Assert.That(exception.Error.RetryAfter).IsEqualTo(TimeSpan.FromSeconds(7));
    }

    /// <summary>Checks the error that OpenRouter reports inside a 200 response.</summary>
    [Test]
    public async Task An_error_in_the_body_of_a_200_response_is_thrown()
    {
        var handler = new FakeHandler(HttpStatusCode.OK, """{"error":{"code":502,"message":"Upstream failed"}}""");

        var exception = await Assert.ThrowsAsync<AiException>(async () => await Provider(handler).CompleteAsync(Request()));

        await Assert.That(exception!.Error.Kind).IsEqualTo(AiErrorKind.ProviderUnavailable);
        await Assert.That(exception.Error.Message).IsEqualTo("Upstream failed");
    }

    /// <summary>Checks a network failure and a timeout.</summary>
    [Test]
    public async Task A_network_failure_and_a_timeout_are_mapped()
    {
        var down = await Assert.ThrowsAsync<AiException>(async () => await Provider(new FakeHandler(new HttpRequestException("boom"))).CompleteAsync(Request()));
        var slow = await Assert.ThrowsAsync<AiException>(async () => await Provider(new FakeHandler(new TaskCanceledException("timeout"))).CompleteAsync(Request()));

        await Assert.That(down!.Error.Kind).IsEqualTo(AiErrorKind.ProviderUnavailable);
        await Assert.That(slow!.Error.Kind).IsEqualTo(AiErrorKind.Timeout);
    }

    /// <summary>Checks that a cancelled token surfaces as a cancellation, not as an error of the provider.</summary>
    [Test]
    public async Task A_cancelled_token_throws_an_operation_canceled_exception()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(async () => await Provider(new FakeHandler(HttpStatusCode.OK, Reply)).CompleteAsync(Request(), cancellation.Token));
    }

    /// <summary>Checks that the key never appears in an error or in the text of the provider.</summary>
    [Test]
    public async Task The_key_never_appears_in_an_exception()
    {
        var handler = new FakeHandler(HttpStatusCode.Unauthorized, """{"error":{"code":401,"message":"No auth"}}""");

        var exception = await Assert.ThrowsAsync<AiException>(async () => await Provider(handler).CompleteAsync(Request()));

        await Assert.That(exception!.ToString().Contains(Secret, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Checks that the provider is found in the registry by its chat capability.</summary>
    [Test]
    public async Task The_registry_finds_the_provider_by_its_chat_capability()
    {
        var registry = new AiProviderRegistry();
        registry.Register(Provider(new FakeHandler(HttpStatusCode.OK, Reply)));

        var chat = registry.Get<IAiChatProvider>("OpenRouter");

        await Assert.That(chat.DisplayName).IsEqualTo("OpenRouter");
    }

    /// <summary>Checks the model list.</summary>
    [Test]
    public async Task The_model_list_has_the_ids_names_and_limits()
    {
        var body = """{"data":[{"id":"openai/gpt-4o","name":"OpenAI: GPT-4o","context_length":128000,"top_provider":{"max_completion_tokens":16384}},{"id":"x/y"}]}""";
        var handler = new FakeHandler(HttpStatusCode.OK, body);

        var models = await Provider(handler).ListModelsAsync();

        await Assert.That(handler.Method).IsEqualTo("GET");
        await Assert.That(handler.Uri).IsEqualTo("https://openrouter.ai/api/v1/models");
        await Assert.That(models.Count).IsEqualTo(2);
        await Assert.That(models[0].DisplayName).IsEqualTo("OpenAI: GPT-4o");
        await Assert.That(models[0].ContextLength).IsEqualTo(128000);
        await Assert.That(models[0].MaxOutputTokens).IsEqualTo(16384);
        await Assert.That(models[1].DisplayName).IsEqualTo("x/y");
    }

    /// <summary>Options that belong to no provider in these tests.</summary>
    private sealed record OtherOptions : IAiRequestOptions;

    /// <summary>A Credential Source with one fixed key.</summary>
    private sealed class FakeCredentials(AiApiKey? key) : ICredentialSource
    {
        /// <inheritdoc/>
        public ValueTask<AiApiKey?> GetKeyAsync(string providerId, CancellationToken cancellationToken = default) => ValueTask.FromResult(key);
    }

    /// <summary>An HTTP handler that records the request and answers with a recorded body or throws.</summary>
    private sealed class FakeHandler : HttpMessageHandler
    {
        /// <summary>The status to answer with.</summary>
        private readonly HttpStatusCode _status;

        /// <summary>The body to answer with.</summary>
        private readonly string _response;

        /// <summary>The exception to throw instead of answering, or <see langword="null"/>.</summary>
        private readonly Exception? _failure;

        /// <summary>Creates a handler that answers with a status and a body.</summary>
        public FakeHandler(HttpStatusCode status, string response)
        {
            _status = status;
            _response = response;
        }

        /// <summary>Creates a handler that throws <paramref name="failure"/>.</summary>
        public FakeHandler(Exception failure)
        {
            _response = "";
            _failure = failure;
        }

        /// <summary>Gets or sets the seconds of the <c>Retry-After</c> header, or <see langword="null"/> for none.</summary>
        public int? RetryAfterSeconds { get; init; }

        /// <summary>Gets the number of requests received.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the method of the last request.</summary>
        public string? Method { get; private set; }

        /// <summary>Gets the address of the last request.</summary>
        public string? Uri { get; private set; }

        /// <summary>Gets the <c>Authorization</c> header of the last request.</summary>
        public string? Authorization { get; private set; }

        /// <summary>Gets the <c>HTTP-Referer</c> header of the last request.</summary>
        public string? Referer { get; private set; }

        /// <summary>Gets the <c>X-OpenRouter-Title</c> header of the last request.</summary>
        public string? Title { get; private set; }

        /// <summary>Gets the body of the last request.</summary>
        public string? Body { get; private set; }

        /// <inheritdoc/>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            Calls++;
            Method = request.Method.Method;
            Uri = request.RequestUri!.AbsoluteUri;
            Authorization = request.Headers.Authorization?.ToString();
            Referer = request.Headers.TryGetValues("HTTP-Referer", out var referer) ? referer.Single() : null;
            Title = request.Headers.TryGetValues("X-OpenRouter-Title", out var title) ? title.Single() : null;
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);

            if (_failure is not null)
                throw _failure;

            var response = new HttpResponseMessage(_status) { Content = new StringContent(_response, Encoding.UTF8, "application/json") };
            if (RetryAfterSeconds is { } seconds)
                response.Headers.RetryAfter = new(TimeSpan.FromSeconds(seconds));

            return response;
        }
    }
}
