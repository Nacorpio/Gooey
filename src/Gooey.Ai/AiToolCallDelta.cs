namespace Gooey.Ai;

/// <summary>A piece of a tool call that the model is writing. The pieces of one call share an <paramref name="Index"/> and are joined in order.</summary>
/// <param name="Index">The position of the call among the calls of the reply.</param>
/// <param name="Id">The identifier of the call, which only the first piece of a call has. Otherwise it is empty.</param>
/// <param name="Name">The name of the tool, which only the first piece of a call has. Otherwise it is empty.</param>
/// <param name="Arguments">The next piece of the JSON text of the arguments. It is valid until the stream is asked for its next event.</param>
public readonly record struct AiToolCallDelta(int Index, ReadOnlyMemory<char> Id, ReadOnlyMemory<char> Name, ReadOnlyMemory<char> Arguments);
