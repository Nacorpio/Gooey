using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Gooey.Ai.OpenRouter;

/// <summary>The AI Provider for OpenRouter, which answers chat requests through its Chat Completions API.</summary>
/// <remarks>
/// <para>The provider asks its <see cref="ICredentialSource"/> for the key on every request and sends it as a Bearer token. It reads the <see cref="OpenRouterOptions"/> of a request and ignores the options of other providers.</para>
/// <para>The same wire format is used by other services, so a different <see cref="OpenRouterProviderOptions.BaseAddress"/> points the provider at a compatible endpoint.</para>
/// <para>This provider does not dispose the <see cref="HttpClient"/> it is given.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var credentials = new EnvironmentCredentialSource(new Dictionary&lt;string, string&gt; { [OpenRouterProvider.ProviderId] = "OPENROUTER_API_KEY" });
/// var provider = new OpenRouterProvider(new HttpClient(), credentials);
/// var response = await provider.CompleteAsync(new AiChatRequest("openai/gpt-4o-mini", [AiChatMessage.User("Hello")]));
/// </code>
/// </example>
public sealed class OpenRouterProvider : IAiChatProvider, IAiStreamingProvider
{
    /// <summary>The identifier of this provider, for the registry and for its Credential Source.</summary>
    public const string ProviderId = "openrouter";

    /// <summary>The client that sends the requests.</summary>
    private readonly HttpClient _http;

    /// <summary>The source of the key.</summary>
    private readonly ICredentialSource _credentials;

    /// <summary>The settings of the provider.</summary>
    private readonly OpenRouterProviderOptions _options;

    /// <summary>The clock that ages the list of models.</summary>
    private readonly TimeProvider _time;

    /// <summary>Lets one call at a time read the list of models.</summary>
    private readonly SemaphoreSlim _modelsGate = new(1, 1);

    /// <summary>The list of models that was read last with the time it was read, or <see langword="null"/> when there is none.</summary>
    private ModelSnapshot? _models;

    /// <summary>The number of times the list was cleared, so a read that began before a clear does not bring the old list back.</summary>
    private int _modelsGeneration;

    /// <summary>Creates a provider that sends its requests with <paramref name="http"/> and reads its key from <paramref name="credentials"/>.</summary>
    /// <param name="http">The client to send requests with. The provider does not dispose it.</param>
    /// <param name="credentials">The source of the key for <see cref="ProviderId"/>.</param>
    /// <param name="options">The settings of the provider, or <see langword="null"/> to use the defaults.</param>
    /// <param name="timeProvider">The clock that ages the list of models, or <see langword="null"/> to use <see cref="TimeProvider.System"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="http"/> or <paramref name="credentials"/> is <see langword="null"/>.</exception>
    public OpenRouterProvider(HttpClient http, ICredentialSource credentials, OpenRouterProviderOptions? options = null, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(credentials);

        _http = http;
        _credentials = credentials;
        _options = options ?? new();
        _time = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc/>
    public string Id => ProviderId;

    /// <inheritdoc/>
    public string DisplayName => "OpenRouter";

    /// <inheritdoc/>
    /// <remarks>The list is kept for <see cref="OpenRouterProviderOptions.ModelCacheDuration"/>, so calls in that time make no request. Use <see cref="ClearModelCache"/> to read it again at once.</remarks>
    public async ValueTask<IReadOnlyList<AiModel>> ListModelsAsync(CancellationToken cancellationToken = default)
    {
        if (TryGetCachedModels() is { } cached)
            return cached;

        await _modelsGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // A caller that waited for the gate finds the list that the one before it read.
            if (TryGetCachedModels() is { } fresh)
                return fresh;

            var generation = Volatile.Read(ref _modelsGeneration);
            using var request = await CreateRequestAsync(HttpMethod.Get, "models", cancellationToken).ConfigureAwait(false);
            using var response = await SendAsync(request, HttpCompletionOption.ResponseContentRead, cancellationToken).ConfigureAwait(false);

            var list = await ReadAsync(response, OpenRouterJsonContext.Default.WireModelList, cancellationToken).ConfigureAwait(false);
            var models = new List<AiModel>(list?.Data?.Count ?? 0);
            foreach (var wire in list?.Data ?? [])
                models.Add(OpenRouterCatalog.ToModel(wire));

            var snapshot = new ModelSnapshot(Array.AsReadOnly(models.ToArray()), _time.GetTimestamp());
            if (generation == Volatile.Read(ref _modelsGeneration))
                Volatile.Write(ref _models, snapshot);

            return snapshot.Models;
        }
        finally
        {
            _modelsGate.Release();
        }
    }

    /// <summary>Forgets the list of models, so the next call to <see cref="ListModelsAsync"/> reads it again.</summary>
    public void ClearModelCache()
    {
        Interlocked.Increment(ref _modelsGeneration);
        Volatile.Write(ref _models, null);
    }

    /// <summary>Gets the list of models when it is still fresh.</summary>
    /// <returns>The list, or <see langword="null"/> when there is none or it is older than <see cref="OpenRouterProviderOptions.ModelCacheDuration"/>.</returns>
    private IReadOnlyList<AiModel>? TryGetCachedModels()
    {
        var snapshot = Volatile.Read(ref _models);
        return snapshot is not null && _time.GetElapsedTime(snapshot.Stamp) < _options.ModelCacheDuration ? snapshot.Models : null;
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> is <see langword="null"/>.</exception>
    public async ValueTask<AiChatResponse> CompleteAsync(AiChatRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await EnsureStructuredOutputAsync(request, cancellationToken).ConfigureAwait(false);

        using var message = await CreateRequestAsync(HttpMethod.Post, "chat/completions", cancellationToken).ConfigureAwait(false);
        message.Content = JsonContent.Create(ToWire(request, stream: false), OpenRouterJsonContext.Default.WireChatRequest);

        using var response = await SendAsync(message, HttpCompletionOption.ResponseContentRead, cancellationToken).ConfigureAwait(false);
        var wire = await ReadAsync(response, OpenRouterJsonContext.Default.WireChatResponse, cancellationToken).ConfigureAwait(false);

        // A request that fails after the headers were sent still answers 200, with an error in the body.
        if (wire is null || wire.Error is not null)
            throw new AiException(MapError(HttpStatusCode.OK, wire?.Error, null));

        if (wire.Choices is not { Count: > 0 } choices)
            throw new AiException(new AiError(AiErrorKind.Unknown, "OpenRouter answered without a choice."));

        var choice = choices[0];
        var text = choice.Message?.Content ?? "";

        var usage = wire.Usage;
        var result = new AiChatResponse(
            text,
            MapFinishReason(choice.FinishReason),
            usage is null
                ? default
                : new AiUsage(
                    usage.PromptTokens,
                    usage.CompletionTokens,
                    usage.PromptTokensDetails?.CachedTokens ?? 0,
                    usage.CompletionTokensDetails?.ReasoningTokens ?? 0,
                    usage.Cost),
            wire.Model ?? request.Model,
            wire.Id);

        // A reply that stopped to call a tool has no text to check. A reply that was cut off by the length limit is invalid JSON, and says so.
        if (request.ResponseFormat is { } format && result.FinishReason != AiFinishReason.ToolCalls && !format.TryValidate(text, out var reason))
        {
            throw new AiException(new AiError(AiErrorKind.InvalidResponse, $"The reply does not match the schema '{format.Name}': {reason}"));
        }

        return result;
    }

    /// <summary>Rejects a request for structured output when the model is known not to support it.</summary>
    /// <param name="request">The request.</param>
    /// <param name="cancellationToken">A token that cancels the lookup of the models.</param>
    /// <exception cref="AiException">The catalog lists the model without <see cref="AiCapabilities.StructuredOutput"/>.</exception>
    /// <remarks>A model that the catalog does not list is let through, because an alias or a new model may support it.</remarks>
    private async ValueTask EnsureStructuredOutputAsync(AiChatRequest request, CancellationToken cancellationToken)
    {
        if (request.ResponseFormat is null)
            return;

        var models = await ListModelsAsync(cancellationToken).ConfigureAwait(false);
        foreach (var model in models)
        {
            if (string.Equals(model.Id, request.Model, StringComparison.Ordinal))
            {
                if (!model.Supports(AiCapabilities.StructuredOutput))
                    throw new AiException(new AiError(AiErrorKind.InvalidRequest, $"The model '{request.Model}' does not support structured output."));

                return;
            }
        }
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> is <see langword="null"/>.</exception>
    public IAsyncEnumerable<AiStreamEvent> StreamAsync(AiChatRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return StreamCoreAsync(request, cancellationToken);
    }

    /// <summary>Sends a streaming request and returns its events.</summary>
    /// <param name="request">The request.</param>
    /// <param name="cancellationToken">A token that cancels the request and closes the connection.</param>
    /// <returns>The events of the reply.</returns>
    private async IAsyncEnumerable<AiStreamEvent> StreamCoreAsync(AiChatRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await EnsureStructuredOutputAsync(request, cancellationToken).ConfigureAwait(false);

        using var message = await CreateRequestAsync(HttpMethod.Post, "chat/completions", cancellationToken).ConfigureAwait(false);
        message.Content = JsonContent.Create(ToWire(request, stream: true), OpenRouterJsonContext.Default.WireChatRequest);
        message.Headers.Accept.ParseAdd("text/event-stream");

        // Disposing the response when the enumeration ends, is cancelled or is abandoned closes the connection.
        using var response = await SendAsync(message, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        var body = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        await using (body.ConfigureAwait(false))
        {
            using var parser = new ChatStreamParser(body);
            while (await parser.MoveNextAsync(cancellationToken).ConfigureAwait(false))
                yield return parser.Current;
        }
    }

    /// <summary>Converts a request to the body that OpenRouter reads.</summary>
    /// <param name="request">The request.</param>
    /// <param name="stream">Whether the reply is streamed.</param>
    /// <returns>The body.</returns>
    private static WireChatRequest ToWire(AiChatRequest request, bool stream)
    {
        var wire = new WireChatRequest
        {
            Model = request.Model,
            MaxTokens = request.MaxTokens,
            Temperature = request.Temperature,
            Stream = stream ? true : null,
        };

        foreach (var message in request.Messages)
            wire.Messages.Add(new WireMessage { Role = RoleName(message.Role), Content = message.Text });

        if (request.ResponseFormat is { } format)
        {
            wire.ResponseFormat = new WireResponseFormat
            {
                JsonSchema = new WireJsonSchema { Name = format.Name, Strict = format.Strict, Schema = format.Schema },
            };

            // Without this, OpenRouter may route to a host that ignores the schema.
            wire.Provider = new WireRouting { RequireParameters = true };
        }

        if (request.GetOptions<OpenRouterOptions>() is not { } options)
            return wire;

        wire.Models = options.FallbackModels is null ? null : [.. options.FallbackModels];
        wire.SessionId = options.SessionId;
        wire.Reasoning = options.ReasoningEffort is { } effort
            ? new WireReasoning { Effort = EffortName(effort) }
            : null;

        if (options.Routing is { } routing)
        {
            wire.Provider = new WireRouting
            {
                Order = routing.Order is null ? null : [.. routing.Order],
                Only = routing.Only is null ? null : [.. routing.Only],
                Ignore = routing.Ignore is null ? null : [.. routing.Ignore],
                AllowFallbacks = routing.AllowFallbacks,
                RequireParameters = routing.RequireParameters ?? (request.ResponseFormat is null ? null : true),
                Zdr = routing.ZeroDataRetention,
                Sort = routing.Sort is { } sort ? SortName(sort) : null,
            };
        }

        return wire;
    }

    /// <summary>Gets the name OpenRouter uses for a role.</summary>
    /// <param name="role">The role.</param>
    /// <returns>The name.</returns>
    private static string RoleName(AiChatRole role) => role switch
    {
        AiChatRole.System => "system",
        AiChatRole.Assistant => "assistant",
        _ => "user",
    };

    /// <summary>Gets the name OpenRouter uses for a reasoning effort.</summary>
    /// <param name="effort">The effort.</param>
    /// <returns>The name.</returns>
    private static string EffortName(OpenRouterReasoningEffort effort) => effort switch
    {
        OpenRouterReasoningEffort.None => "none",
        OpenRouterReasoningEffort.Minimal => "minimal",
        OpenRouterReasoningEffort.Low => "low",
        OpenRouterReasoningEffort.Medium => "medium",
        OpenRouterReasoningEffort.High => "high",
        _ => "max",
    };

    /// <summary>Gets the name OpenRouter uses for a host preference.</summary>
    /// <param name="sort">The preference.</param>
    /// <returns>The name.</returns>
    private static string SortName(OpenRouterSort sort) => sort switch
    {
        OpenRouterSort.Throughput => "throughput",
        OpenRouterSort.Latency => "latency",
        _ => "price",
    };

    /// <summary>Maps the finish reason of OpenRouter to <see cref="AiFinishReason"/>.</summary>
    /// <param name="reason">The reason OpenRouter gave, or <see langword="null"/>.</param>
    /// <returns>The finish reason.</returns>
    private static AiFinishReason MapFinishReason(string? reason) => reason switch
    {
        "stop" => AiFinishReason.Stop,
        "length" => AiFinishReason.Length,
        "tool_calls" => AiFinishReason.ToolCalls,
        "content_filter" => AiFinishReason.ContentFilter,
        "error" => AiFinishReason.Error,
        _ => AiFinishReason.Unknown,
    };

    /// <summary>Creates a request to <paramref name="path"/> that carries the key.</summary>
    /// <param name="method">The HTTP method.</param>
    /// <param name="path">The path below the base address.</param>
    /// <param name="cancellationToken">A token that cancels the lookup of the key.</param>
    /// <returns>The request.</returns>
    /// <exception cref="AiException">The Credential Source has no key.</exception>
    private async ValueTask<HttpRequestMessage> CreateRequestAsync(HttpMethod method, string path, CancellationToken cancellationToken)
    {
        var key = await _credentials.GetKeyAsync(ProviderId, cancellationToken).ConfigureAwait(false)
            ?? throw new AiException(new AiError(AiErrorKind.Authentication, "No key is available for OpenRouter."));

        var request = new HttpRequestMessage(method, new Uri(_options.BaseAddress, path));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key.Reveal());

        if (_options.AppAddress is { } address)
            request.Headers.TryAddWithoutValidation("HTTP-Referer", address.AbsoluteUri);

        if (_options.AppName is { } name)
            request.Headers.TryAddWithoutValidation("X-OpenRouter-Title", name);

        return request;
    }

    /// <summary>Sends a request and turns every failure into an <see cref="AiException"/>.</summary>
    /// <param name="request">The request.</param>
    /// <param name="completion">Whether to wait for the whole body or only for the headers.</param>
    /// <param name="cancellationToken">A token that cancels the request.</param>
    /// <returns>The response, whose status is a success.</returns>
    /// <exception cref="AiException">The request failed or OpenRouter answered with an error.</exception>
    private async ValueTask<HttpResponseMessage> SendAsync(HttpRequestMessage request, HttpCompletionOption completion, CancellationToken cancellationToken)
    {
        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request, completion, cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException exception)
        {
            throw new AiException(new AiError(AiErrorKind.ProviderUnavailable, "OpenRouter could not be reached."), exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new AiException(new AiError(AiErrorKind.Timeout, "OpenRouter did not answer in time."), exception);
        }

        if (response.IsSuccessStatusCode)
            return response;

        using (response)
        {
            WireError? error = null;
            try
            {
                var envelope = await ReadAsync(response, OpenRouterJsonContext.Default.WireErrorEnvelope, cancellationToken).ConfigureAwait(false);
                error = envelope?.Error;
            }
            catch (AiException)
            {
                // A body that is not JSON still has a status to map.
            }

            throw new AiException(MapError(response.StatusCode, error, response.Headers.RetryAfter));
        }
    }

    /// <summary>Reads the JSON body of a response.</summary>
    /// <typeparam name="T">The type of the body.</typeparam>
    /// <param name="response">The response.</param>
    /// <param name="typeInfo">The generated JSON metadata of <typeparamref name="T"/>.</param>
    /// <param name="cancellationToken">A token that cancels the read.</param>
    /// <returns>The body, or <see langword="null"/> when it is the JSON value <c>null</c>.</returns>
    /// <exception cref="AiException">The body is not valid JSON of that shape.</exception>
    private static async ValueTask<T?> ReadAsync<T>(HttpResponseMessage response, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> typeInfo, CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            return await response.Content.ReadFromJsonAsync(typeInfo, cancellationToken).ConfigureAwait(false);
        }
        catch (JsonException exception)
        {
            throw new AiException(new AiError(AiErrorKind.Unknown, "OpenRouter answered with a body that is not valid."), exception);
        }
        catch (HttpRequestException exception)
        {
            throw new AiException(new AiError(AiErrorKind.ProviderUnavailable, "The answer of OpenRouter was cut off."), exception);
        }
    }

    /// <summary>Maps an error of OpenRouter to an <see cref="AiError"/>.</summary>
    /// <param name="status">The HTTP status of the response.</param>
    /// <param name="error">The error in the body, or <see langword="null"/> when there is none.</param>
    /// <param name="retryAfter">The <c>Retry-After</c> header, or <see langword="null"/>.</param>
    /// <returns>The error.</returns>
    internal static AiError MapError(HttpStatusCode status, WireError? error, RetryConditionHeaderValue? retryAfter)
    {
        int? code = null;
        if (error?.Code is { ValueKind: JsonValueKind.Number } element && element.TryGetInt32(out var number))
            code = number;

        var statusCode = status == HttpStatusCode.OK ? code ?? 0 : (int)status;

        var kind = error?.Metadata?.ErrorType switch
        {
            "context_length_exceeded" => AiErrorKind.ContextTooLong,
            "rate_limit_exceeded" => AiErrorKind.RateLimited,
            "payment_required" => AiErrorKind.QuotaExceeded,
            "content_policy_violation" => AiErrorKind.ContentBlocked,
            "provider_unavailable" or "provider_overloaded" => AiErrorKind.ProviderUnavailable,
            "timeout" => AiErrorKind.Timeout,
            "authentication" => AiErrorKind.Authentication,
            "invalid_request" => AiErrorKind.InvalidRequest,
            _ => statusCode switch
            {
                401 => AiErrorKind.Authentication,
                402 => AiErrorKind.QuotaExceeded,
                403 => AiErrorKind.Authentication,
                400 => AiErrorKind.InvalidRequest,
                408 => AiErrorKind.Timeout,
                429 => AiErrorKind.RateLimited,
                >= 500 => AiErrorKind.ProviderUnavailable,
                _ => AiErrorKind.Unknown,
            },
        };

        TimeSpan? wait = retryAfter?.Delta ?? (retryAfter?.Date is { } date ? date - DateTimeOffset.UtcNow : null);
        if (wait < TimeSpan.Zero)
            wait = TimeSpan.Zero;

        var message = error?.Message is { Length: > 0 } text
            ? text
            : string.Create(CultureInfo.InvariantCulture, $"OpenRouter answered with status {statusCode}.");

        return new AiError(kind, message, statusCode == 0 ? null : statusCode.ToString(CultureInfo.InvariantCulture), wait);
    }

    /// <summary>A list of models and the time it was read.</summary>
    /// <param name="Models">The models, which callers cannot change.</param>
    /// <param name="Stamp">The timestamp of the clock at the time of the read.</param>
    private sealed record ModelSnapshot(IReadOnlyList<AiModel> Models, long Stamp);
}
