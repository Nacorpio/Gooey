namespace Gooey.Ai.OpenRouter;

/// <summary>The settings of a chat request that only OpenRouter understands.</summary>
/// <remarks>
/// <para>Add this to <see cref="AiChatRequest.Options"/>. Other providers ignore it. A setting that is <see langword="null"/> is left out of the request, so OpenRouter uses its own default.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var request = new AiChatRequest("openai/gpt-4o-mini", [AiChatMessage.User("Hello")])
/// {
///     Options = [new OpenRouterOptions { FallbackModels = ["anthropic/claude-haiku-4.5"], Routing = new() { Sort = OpenRouterSort.Price } }],
/// };
/// </code>
/// </example>
public sealed record OpenRouterOptions : IAiRequestOptions
{
    /// <summary>Gets or sets the models to try, in order, when the requested model fails. The default is <see langword="null"/>.</summary>
    public IReadOnlyList<string>? FallbackModels { get; init; }

    /// <summary>Gets or sets which hosts OpenRouter may use. The default is <see langword="null"/>.</summary>
    public OpenRouterRouting? Routing { get; init; }

    /// <summary>Gets or sets how much the model reasons. The default is <see langword="null"/>.</summary>
    public OpenRouterReasoningEffort? ReasoningEffort { get; init; }

    /// <summary>Gets or sets an identifier that keeps follow-up requests on the same host, which helps prompt caching. The default is <see langword="null"/>.</summary>
    public string? SessionId { get; init; }
}
