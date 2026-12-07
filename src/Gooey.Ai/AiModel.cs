namespace Gooey.Ai;

/// <summary>One model that a provider offers, and what it can do.</summary>
/// <param name="Id">The identifier the provider uses for the model, for example <c>openai/gpt-4o</c>.</param>
/// <param name="DisplayName">The name shown to users.</param>
/// <param name="Capabilities">What the model can do. The default is <see cref="AiCapabilities.None"/>.</param>
/// <param name="ContextLength">The most tokens the model reads and writes together, or <see langword="null"/> when the provider does not say.</param>
/// <param name="MaxOutputTokens">The most tokens the model writes in one response, or <see langword="null"/> when the provider does not say.</param>
public sealed record AiModel(
    string Id,
    string DisplayName,
    AiCapabilities Capabilities = AiCapabilities.None,
    int? ContextLength = null,
    int? MaxOutputTokens = null)
{
    /// <summary>Gets or sets the kinds of content the model reads. The default is <see cref="AiModalities.None"/>, which means the provider did not say.</summary>
    public AiModalities InputModalities { get; init; }

    /// <summary>Gets or sets the kinds of content the model writes. The default is <see cref="AiModalities.None"/>, which means the provider did not say.</summary>
    public AiModalities OutputModalities { get; init; }

    /// <summary>Gets or sets what the model costs, or <see langword="null"/> when the price is not known, for example when it depends on the host that serves the request. The default is <see langword="null"/>.</summary>
    public AiPricing? Pricing { get; init; }

    /// <summary>Gets whether the model has every capability in <paramref name="capabilities"/>.</summary>
    /// <param name="capabilities">The capabilities to check, which may be several.</param>
    /// <returns><see langword="true"/> when the model has all of them.</returns>
    public bool Supports(AiCapabilities capabilities) => (Capabilities & capabilities) == capabilities;
}
