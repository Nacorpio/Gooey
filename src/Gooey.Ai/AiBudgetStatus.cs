namespace Gooey.Ai;

/// <summary>What a budget has used and what it has left, for a UI to show.</summary>
/// <param name="UsedCost">The cost of the requests counted so far.</param>
/// <param name="UsedTokens">The tokens of the requests counted so far.</param>
/// <param name="RemainingCost">The cost left, or <see langword="null"/> when the budget has no cost limit. It is never below 0.</param>
/// <param name="RemainingTokens">The tokens left, or <see langword="null"/> when the budget has no token limit. It is never below 0.</param>
public readonly record struct AiBudgetStatus(decimal UsedCost, long UsedTokens, decimal? RemainingCost, long? RemainingTokens)
{
    /// <summary>Gets whether a limit is reached, so the next request is refused.</summary>
    public bool IsExhausted => RemainingCost is <= 0 || RemainingTokens is <= 0;
}
