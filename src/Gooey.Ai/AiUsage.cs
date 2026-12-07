namespace Gooey.Ai;

/// <summary>What one request used, so an app can show the tokens and the cost of a message.</summary>
/// <param name="InputTokens">The tokens the model read, including <paramref name="CachedTokens"/>.</param>
/// <param name="OutputTokens">The tokens the model wrote, including <paramref name="ReasoningTokens"/>.</param>
/// <param name="CachedTokens">The part of <paramref name="InputTokens"/> that the provider served from its cache. The default is 0.</param>
/// <param name="ReasoningTokens">The part of <paramref name="OutputTokens"/> that the model spent reasoning. The default is 0.</param>
/// <param name="Cost">What the request cost, in the provider's credits (US dollars for OpenRouter), or <see langword="null"/> when the provider does not report it.</param>
public readonly record struct AiUsage(
    int InputTokens,
    int OutputTokens,
    int CachedTokens = 0,
    int ReasoningTokens = 0,
    decimal? Cost = null)
{
    /// <summary>Gets the tokens the model read and wrote together.</summary>
    public int TotalTokens => InputTokens + OutputTokens;
}
