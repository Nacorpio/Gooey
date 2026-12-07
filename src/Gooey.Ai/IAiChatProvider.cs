namespace Gooey.Ai;

/// <summary>An AI Provider that answers chat requests.</summary>
/// <example>
/// <code language="csharp">
/// var chat = registry.Get&lt;IAiChatProvider&gt;("openrouter");
/// var response = await chat.CompleteAsync(new AiChatRequest("openai/gpt-4o-mini", [AiChatMessage.User("Hello")]));
/// Console.WriteLine($"{response.Text} ({response.Usage.TotalTokens} tokens)");
/// </code>
/// </example>
public interface IAiChatProvider : IAiProvider
{
    /// <summary>Sends a chat to a model and waits for the whole reply.</summary>
    /// <param name="request">The chat to continue.</param>
    /// <param name="cancellationToken">A token that cancels the request.</param>
    /// <returns>The reply, with its usage.</returns>
    /// <exception cref="AiException">The provider failed or refused the request. <see cref="AiException.Error"/> says why.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public ValueTask<AiChatResponse> CompleteAsync(AiChatRequest request, CancellationToken cancellationToken = default);
}
