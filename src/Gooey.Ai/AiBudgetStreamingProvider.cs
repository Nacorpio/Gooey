using System.Runtime.CompilerServices;

namespace Gooey.Ai;

/// <summary>An <see cref="AiBudgetProvider"/> for a provider that also streams, which counts the usage that a stream reports.</summary>
/// <typeparam name="T">The type of the provider to wrap, which answers both complete and streamed chats.</typeparam>
/// <example>
/// <code language="csharp">
/// var budget = new AiBudget(AiBudgetScope.Day, AiBudgetLimit.OfCost(1.00m));
/// var guarded = new AiBudgetStreamingProvider&lt;OpenRouterProvider&gt;(openRouter, budget);
/// await foreach (var item in guarded.StreamAsync(request)) { }
/// </code>
/// </example>
public sealed class AiBudgetStreamingProvider<T> : AiBudgetProvider, IAiStreamingProvider
    where T : IAiChatProvider, IAiStreamingProvider
{
    /// <summary>The provider that streams.</summary>
    private readonly IAiStreamingProvider _streaming;

    /// <summary>Creates a provider that counts the usage of <paramref name="inner"/> against <paramref name="budgets"/>.</summary>
    /// <param name="inner">The provider to wrap, which answers both complete and streamed chats.</param>
    /// <param name="budgets">The budgets that every request counts against.</param>
    /// <exception cref="ArgumentNullException"><paramref name="inner"/> or <paramref name="budgets"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="budgets"/> is empty or has a <see langword="null"/> budget.</exception>
    public AiBudgetStreamingProvider(T inner, params AiBudget[] budgets)
        : base(inner, budgets)
    {
        _streaming = inner;
    }

    /// <inheritdoc/>
    /// <exception cref="AiException">A budget is used up before the stream starts.</exception>
    public IAsyncEnumerable<AiStreamEvent> StreamAsync(AiChatRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        EnsureRoom();
        return StreamCoreAsync(request, cancellationToken);
    }

    /// <summary>Streams the reply and counts its usage event.</summary>
    private async IAsyncEnumerable<AiStreamEvent> StreamCoreAsync(AiChatRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var item in _streaming.StreamAsync(request, cancellationToken).ConfigureAwait(false))
        {
            if (item.TryGetValue(out AiUsage usage))
                Record(usage);

            yield return item;
        }
    }
}
