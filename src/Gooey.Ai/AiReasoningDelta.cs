namespace Gooey.Ai;

/// <summary>A piece of the reasoning that the model has just written before its answer.</summary>
/// <param name="Text">The new text. It is valid until the stream is asked for its next event.</param>
public readonly record struct AiReasoningDelta(ReadOnlyMemory<char> Text);
