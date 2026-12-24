namespace Gooey.Ai;

/// <summary>An <see cref="AiRedactionProvider"/> for a provider that also streams, which redacts streamed requests too.</summary>
/// <typeparam name="T">The type of the provider to wrap, which answers both complete and streamed chats.</typeparam>
/// <example>
/// <code language="csharp">
/// var safe = new AiRedactionStreamingProvider&lt;OpenRouterProvider&gt;(openRouter, [AiPatternRedactionRule.ApiKeys]);
/// </code>
/// </example>
public sealed class AiRedactionStreamingProvider<T> : AiRedactionProvider, IAiStreamingProvider
    where T : IAiChatProvider, IAiStreamingProvider
{
    /// <summary>The provider that streams.</summary>
    private readonly IAiStreamingProvider _streaming;

    /// <summary>Creates a provider that applies <paramref name="rules"/> to the requests for <paramref name="inner"/>.</summary>
    /// <param name="inner">The provider to wrap.</param>
    /// <param name="rules">The rules to apply, in order.</param>
    /// <exception cref="ArgumentNullException"><paramref name="inner"/> or <paramref name="rules"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="rules"/> has a <see langword="null"/> rule.</exception>
    public AiRedactionStreamingProvider(T inner, IEnumerable<IAiRedactionRule> rules)
        : base(inner, rules)
    {
        _streaming = inner;
    }

    /// <inheritdoc/>
    public IAsyncEnumerable<AiStreamEvent> StreamAsync(AiChatRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return _streaming.StreamAsync(Redact(request), cancellationToken);
    }
}
