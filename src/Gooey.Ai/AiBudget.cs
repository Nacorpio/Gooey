namespace Gooey.Ai;

/// <summary>A limit on what requests may use, and the count of what they have used.</summary>
/// <remarks>
/// <para>Usage is counted from the usage that each response reports. A request is refused only before it starts, so the request that crosses the limit completes and the next one fails with <see cref="AiErrorKind.QuotaExceeded"/>. A cost limit counts only the responses that report a cost.</para>
/// <para>One budget can be shared by several providers and is safe to use from several threads.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var budget = new AiBudget(AiBudgetScope.Day, AiBudgetLimit.OfCost(2.00m));
/// var chat = new AiBudgetProvider(openRouter, budget);
/// Console.WriteLine($"{budget.Status.RemainingCost} left today");
/// </code>
/// </example>
public sealed class AiBudget
{
    /// <summary>The clock that tells the day.</summary>
    private readonly TimeProvider _time;

    /// <summary>Guards the counts.</summary>
    private readonly Lock _gate = new();

    /// <summary>The cost counted so far.</summary>
    private decimal _usedCost;

    /// <summary>The tokens counted so far.</summary>
    private long _usedTokens;

    /// <summary>The day that the counts belong to, for <see cref="AiBudgetScope.Day"/>.</summary>
    private DateOnly _day;

    /// <summary>Creates a budget that has used nothing.</summary>
    /// <param name="scope">Which requests share the budget.</param>
    /// <param name="limit">What the requests may use.</param>
    /// <param name="timeProvider">The clock that tells the day, or <see langword="null"/> to use <see cref="TimeProvider.System"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="limit"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="limit"/> sets neither a cost nor a token limit.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A limit in <paramref name="limit"/> is negative.</exception>
    public AiBudget(AiBudgetScope scope, AiBudgetLimit limit, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(limit);

        if (limit.MaxCost is null && limit.MaxTokens is null)
            throw new ArgumentException("A budget needs a cost limit, a token limit or both.", nameof(limit));

        ArgumentOutOfRangeException.ThrowIfNegative(limit.MaxCost ?? 0);
        ArgumentOutOfRangeException.ThrowIfNegative(limit.MaxTokens ?? 0);

        Scope = scope;
        Limit = limit;
        _time = timeProvider ?? TimeProvider.System;
        _day = Today();
    }

    /// <summary>Gets which requests share the budget.</summary>
    public AiBudgetScope Scope { get; }

    /// <summary>Gets what the requests may use.</summary>
    public AiBudgetLimit Limit { get; }

    /// <summary>Gets what has been used and what is left.</summary>
    public AiBudgetStatus Status
    {
        get
        {
            lock (_gate)
            {
                RollOver();
                return new AiBudgetStatus(
                    _usedCost,
                    _usedTokens,
                    Limit.MaxCost is { } cost ? Math.Max(0, cost - _usedCost) : null,
                    Limit.MaxTokens is { } tokens ? Math.Max(0, tokens - _usedTokens) : null);
            }
        }
    }

    /// <summary>Forgets what has been used, for example when the user raises the limit by hand or starts a new session.</summary>
    public void Reset()
    {
        lock (_gate)
        {
            _usedCost = 0;
            _usedTokens = 0;
            _day = Today();
        }
    }

    /// <summary>Fails when the limit is already reached.</summary>
    /// <exception cref="AiException">The budget is used up. <see cref="AiException.Error"/> has the kind <see cref="AiErrorKind.QuotaExceeded"/>.</exception>
    internal void EnsureRoom()
    {
        var status = Status;
        if (!status.IsExhausted)
            return;

        var what = status.RemainingCost is <= 0 ? "cost" : "token";
        throw new AiException(new AiError(AiErrorKind.QuotaExceeded, $"The {ScopeName()} {what} budget is used up."));
    }

    /// <summary>Counts what a response used.</summary>
    /// <param name="usage">The usage the response reported.</param>
    internal void Record(AiUsage usage)
    {
        lock (_gate)
        {
            RollOver();
            _usedTokens += usage.TotalTokens;
            _usedCost += usage.Cost ?? 0;
        }
    }

    /// <summary>Starts the counts again when a daily budget has moved to a new day. Callers hold the lock.</summary>
    private void RollOver()
    {
        if (Scope != AiBudgetScope.Day)
            return;

        var today = Today();
        if (today == _day)
            return;

        _day = today;
        _usedCost = 0;
        _usedTokens = 0;
    }

    /// <summary>Gets the current UTC day.</summary>
    private DateOnly Today() => DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime);

    /// <summary>Gets the name of the scope for a message.</summary>
    private string ScopeName() => Scope switch
    {
        AiBudgetScope.Session => "session",
        AiBudgetScope.Agent => "agent",
        _ => "daily",
    };
}
