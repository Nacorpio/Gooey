namespace Gooey.Ai;

/// <summary>The last event of a stream that ended normally.</summary>
/// <param name="FinishReason">Why the model stopped.</param>
public readonly record struct AiCompleted(AiFinishReason FinishReason);
