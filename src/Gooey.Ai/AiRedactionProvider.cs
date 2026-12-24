namespace Gooey.Ai;

/// <summary>An AI Provider that removes secrets and personal data from every chat request before it reaches the provider it wraps.</summary>
/// <remarks>
/// <para>The wrapped provider, and any middleware around this one, sees only the redacted request. Rules run on the text of the messages, in the order given. To also redact streamed requests, wrap the provider with <see cref="AiRedactionStreamingProvider{T}"/> instead.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var safe = new AiRedactionProvider(openRouter, [new AiLiteralRedactionRule(["hunter2"]), AiPatternRedactionRule.ApiKeys, AiPatternRedactionRule.EmailAddresses]);
/// </code>
/// </example>
public class AiRedactionProvider : IAiChatProvider
{
    /// <summary>The provider that answers.</summary>
    private readonly IAiChatProvider _inner;

    /// <summary>Creates a provider that applies <paramref name="rules"/> to the requests for <paramref name="inner"/>.</summary>
    /// <param name="inner">The provider to wrap.</param>
    /// <param name="rules">The rules to apply, in order.</param>
    /// <exception cref="ArgumentNullException"><paramref name="inner"/> or <paramref name="rules"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="rules"/> has a <see langword="null"/> rule.</exception>
    public AiRedactionProvider(IAiChatProvider inner, IEnumerable<IAiRedactionRule> rules)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentNullException.ThrowIfNull(rules);

        var list = rules.ToArray();
        if (Array.IndexOf(list, null) >= 0)
            throw new ArgumentException("A rule is null.", nameof(rules));

        _inner = inner;
        Rules = Array.AsReadOnly(list);
    }

    /// <summary>Gets the rules, in the order they are applied.</summary>
    public IReadOnlyList<IAiRedactionRule> Rules { get; }

    /// <inheritdoc/>
    public string Id => _inner.Id;

    /// <inheritdoc/>
    public string DisplayName => _inner.DisplayName;

    /// <inheritdoc/>
    public ValueTask<IReadOnlyList<AiModel>> ListModelsAsync(CancellationToken cancellationToken = default) => _inner.ListModelsAsync(cancellationToken);

    /// <inheritdoc/>
    public ValueTask<AiChatResponse> CompleteAsync(AiChatRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return _inner.CompleteAsync(Redact(request), cancellationToken);
    }

    /// <summary>Removes secrets from a request.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The cleaned copy.</returns>
    protected AiChatRequest Redact(AiChatRequest request) => AiRedactor.Apply(request, Rules);
}
