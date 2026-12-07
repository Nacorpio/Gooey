namespace Gooey.Ai.OpenRouter;

/// <summary>What OpenRouter prefers when it picks a host for a model.</summary>
public enum OpenRouterSort
{
    /// <summary>The lowest price.</summary>
    Price,

    /// <summary>The most tokens per second.</summary>
    Throughput,

    /// <summary>The shortest time to the first token.</summary>
    Latency,
}
