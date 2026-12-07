namespace Gooey.Ai;

/// <summary>The last event of a stream that failed after it had started.</summary>
/// <param name="Error">What went wrong.</param>
public readonly record struct AiFailed(AiError Error);
