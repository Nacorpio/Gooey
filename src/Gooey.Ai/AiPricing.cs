namespace Gooey.Ai;

/// <summary>What a model costs for one million tokens.</summary>
/// <param name="InputPerMillion">The price of one million input tokens, in the provider's credits (US dollars for OpenRouter).</param>
/// <param name="OutputPerMillion">The price of one million output tokens, in the same credits.</param>
/// <param name="CachedInputPerMillion">The price of one million input tokens that the provider serves from its cache, or <see langword="null"/> when the provider does not say.</param>
public readonly record struct AiPricing(decimal InputPerMillion, decimal OutputPerMillion, decimal? CachedInputPerMillion = null);
