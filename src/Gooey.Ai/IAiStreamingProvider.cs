namespace Gooey.Ai;

/// <summary>An AI Provider that streams a reply while the model writes it.</summary>
/// <example>
/// <code language="csharp">
/// var streaming = registry.Get&lt;IAiStreamingProvider&gt;("openrouter");
/// await foreach (var item in streaming.StreamAsync(new AiChatRequest("openai/gpt-4o-mini", [AiChatMessage.User("Hello")])))
/// {
///     switch (item)
///     {
///         case AiTextDelta text: Console.Write(text.Text.Span); break;
///         case AiReasoningDelta: break;
///         case AiToolCallDelta: break;
///         case AiUsage usage: Console.WriteLine($" ({usage.TotalTokens} tokens)"); break;
///         case AiCompleted done: Console.WriteLine(done.FinishReason); break;
///         case AiFailed failed: Console.WriteLine(failed.Error.Message); break;
///         case null: break;
///     }
/// }
/// </code>
/// </example>
public interface IAiStreamingProvider : IAiProvider
{
    /// <summary>Sends a chat to a model and returns its reply as it is written.</summary>
    /// <param name="request">The chat to continue.</param>
    /// <param name="cancellationToken">A token that cancels the request. Cancelling it, or disposing the enumerator early, closes the connection.</param>
    /// <returns>The events of the reply. Deltas come first, then the usage when the provider reports it, then <see cref="AiCompleted"/>. A failure after the reply has started ends the stream with <see cref="AiFailed"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> is <see langword="null"/>.</exception>
    /// <exception cref="AiException">The provider refused the request before the reply started. <see cref="AiException.Error"/> says why.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public IAsyncEnumerable<AiStreamEvent> StreamAsync(AiChatRequest request, CancellationToken cancellationToken = default);
}
