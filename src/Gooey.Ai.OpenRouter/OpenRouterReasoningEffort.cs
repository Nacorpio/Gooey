namespace Gooey.Ai.OpenRouter;

/// <summary>How much a model reasons before it answers.</summary>
public enum OpenRouterReasoningEffort
{
    /// <summary>The model reasons as little as it can.</summary>
    Minimal,

    /// <summary>The model reasons a little.</summary>
    Low,

    /// <summary>The model reasons a moderate amount.</summary>
    Medium,

    /// <summary>The model reasons as much as it can.</summary>
    High,
}
