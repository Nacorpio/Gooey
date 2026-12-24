namespace Gooey.Ai;

/// <summary>An AI Provider that stops chat requests when a budget is used up, and passes all others to the provider it wraps.</summary>
/// <remarks>
/// <para>It has the identity and the models of the provider it wraps, so it takes its place in a registry. Every budget it is given must have room, and each one counts the usage of every response. To also stop streamed requests, wrap the provider with <see cref="AiBudgetStreamingProvider{T}"/> instead.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var budget = new AiBudget(AiBudgetScope.Session, AiBudgetLimit.OfTokens(50_000));
/// registry.Register(new AiBudgetProvider(openRouter, budget));
/// </code>
/// </example>
public class AiBudgetProvider : IAiChatProvider
{
    /// <summary>The provider that answers.</summary>
    private readonly IAiChatProvider _inner;

    /// <summary>Creates a provider that counts the usage of <paramref name="inner"/> against <paramref name="budgets"/>.</summary>
    /// <param name="inner">The provider to wrap.</param>
    /// <param name="budgets">The budgets that every request counts against, for example one for the session and one for the day.</param>
    /// <exception cref="ArgumentNullException"><paramref name="inner"/> or <paramref name="budgets"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="budgets"/> is empty or has a <see langword="null"/> budget.</exception>
    public AiBudgetProvider(IAiChatProvider inner, params AiBudget[] budgets)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentNullException.ThrowIfNull(budgets);

        if (budgets.Length == 0 || Array.IndexOf(budgets, null) >= 0)
            throw new ArgumentException("Give at least one budget, and no null budget.", nameof(budgets));

        _inner = inner;
        Budgets = Array.AsReadOnly((AiBudget[])budgets.Clone());
    }

    /// <summary>Gets the budgets that every request counts against.</summary>
    public IReadOnlyList<AiBudget> Budgets { get; }

    /// <inheritdoc/>
    public string Id => _inner.Id;

    /// <inheritdoc/>
    public string DisplayName => _inner.DisplayName;

    /// <inheritdoc/>
    public ValueTask<IReadOnlyList<AiModel>> ListModelsAsync(CancellationToken cancellationToken = default) => _inner.ListModelsAsync(cancellationToken);

    /// <inheritdoc/>
    /// <exception cref="AiException">A budget is used up (<see cref="AiErrorKind.QuotaExceeded"/>), or the wrapped provider failed.</exception>
    public async ValueTask<AiChatResponse> CompleteAsync(AiChatRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        EnsureRoom();

        var response = await _inner.CompleteAsync(request, cancellationToken).ConfigureAwait(false);
        Record(response.Usage);
        return response;
    }

    /// <summary>Fails when any budget is used up.</summary>
    /// <exception cref="AiException">A budget is used up.</exception>
    protected void EnsureRoom()
    {
        foreach (var budget in Budgets)
            budget.EnsureRoom();
    }

    /// <summary>Counts the usage of a response against every budget.</summary>
    /// <param name="usage">The usage.</param>
    protected void Record(AiUsage usage)
    {
        foreach (var budget in Budgets)
            budget.Record(usage);
    }
}
