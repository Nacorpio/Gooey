namespace Gooey.Ai;

/// <summary>How much a budget lets requests use: an amount of cost, a number of tokens, or both.</summary>
/// <param name="MaxCost">The most the requests may cost, in the provider's credits (US dollars for OpenRouter), or <see langword="null"/> for no cost limit.</param>
/// <param name="MaxTokens">The most tokens, input and output together, that the requests may use, or <see langword="null"/> for no token limit.</param>
public sealed record AiBudgetLimit(decimal? MaxCost = null, long? MaxTokens = null)
{
    /// <summary>Creates a limit on cost alone.</summary>
    /// <param name="maxCost">The most the requests may cost.</param>
    /// <returns>The limit.</returns>
    public static AiBudgetLimit OfCost(decimal maxCost) => new(MaxCost: maxCost);

    /// <summary>Creates a limit on tokens alone.</summary>
    /// <param name="maxTokens">The most tokens the requests may use.</param>
    /// <returns>The limit.</returns>
    public static AiBudgetLimit OfTokens(long maxTokens) => new(MaxTokens: maxTokens);
}
