namespace Gooey.Ai;

/// <summary>A piece of the reply text that the model has just written.</summary>
/// <param name="Text">The new text. It is valid until the stream is asked for its next event, so copy it (for example with <see cref="ReadOnlyMemory{T}.ToString"/>) when it must outlive that.</param>
public readonly record struct AiTextDelta(ReadOnlyMemory<char> Text);
