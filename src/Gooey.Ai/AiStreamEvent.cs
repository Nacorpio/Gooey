using System.Runtime.CompilerServices;

namespace Gooey.Ai;

/// <summary>One event of a streamed reply: a piece of text, reasoning or a tool call, the usage, the end, or a failure.</summary>
/// <remarks>
/// <para>It is a union of <see cref="AiTextDelta"/>, <see cref="AiReasoningDelta"/>, <see cref="AiToolCallDelta"/>, <see cref="AiUsage"/>, <see cref="AiCompleted"/> and <see cref="AiFailed"/>, written by hand with the non-boxing access pattern: creating an event and reading it allocates nothing, and a <see langword="switch"/> over it is checked for exhaustiveness. <c>default</c> has no case, and <see cref="HasValue"/> is <see langword="false"/> for it.</para>
/// <para>The text of a delta points into a buffer that the stream reuses. It stays valid until the stream is asked for its next event.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// await foreach (var item in streaming.StreamAsync(request))
/// {
///     if (item.TryGetValue(out AiTextDelta delta))
///         Console.Write(delta.Text.Span);
/// }
/// </code>
/// </example>
[Union]
public readonly struct AiStreamEvent : IUnion
{
    /// <summary>The tag of a text delta.</summary>
    private const byte TextTag = 1;

    /// <summary>The tag of a reasoning delta.</summary>
    private const byte ReasoningTag = 2;

    /// <summary>The tag of a tool call delta.</summary>
    private const byte ToolCallTag = 3;

    /// <summary>The tag of a usage event.</summary>
    private const byte UsageTag = 4;

    /// <summary>The tag of a completed event.</summary>
    private const byte CompletedTag = 5;

    /// <summary>The tag of a failed event.</summary>
    private const byte FailedTag = 6;

    /// <summary>The case, or <c>0</c> for no case.</summary>
    private readonly byte _tag;

    /// <summary>The text of a text delta or a reasoning delta, or the arguments of a tool call delta.</summary>
    private readonly ReadOnlyMemory<char> _text;

    /// <summary>The identifier of a tool call delta.</summary>
    private readonly ReadOnlyMemory<char> _id;

    /// <summary>The tool name of a tool call delta.</summary>
    private readonly ReadOnlyMemory<char> _name;

    /// <summary>The index of a tool call delta, or the finish reason of a completed event.</summary>
    private readonly int _number;

    /// <summary>The usage of a usage event.</summary>
    private readonly AiUsage _usage;

    /// <summary>The error of a failed event.</summary>
    private readonly AiError? _error;

    /// <summary>Creates an event that holds a piece of text.</summary>
    /// <param name="value">The delta.</param>
    public AiStreamEvent(AiTextDelta value) => (_tag, _text) = (TextTag, value.Text);

    /// <summary>Creates an event that holds a piece of reasoning.</summary>
    /// <param name="value">The delta.</param>
    public AiStreamEvent(AiReasoningDelta value) => (_tag, _text) = (ReasoningTag, value.Text);

    /// <summary>Creates an event that holds a piece of a tool call.</summary>
    /// <param name="value">The delta.</param>
    public AiStreamEvent(AiToolCallDelta value) => (_tag, _number, _id, _name, _text) = (ToolCallTag, value.Index, value.Id, value.Name, value.Arguments);

    /// <summary>Creates an event that holds the usage of the request.</summary>
    /// <param name="value">The usage.</param>
    public AiStreamEvent(AiUsage value) => (_tag, _usage) = (UsageTag, value);

    /// <summary>Creates an event that marks the normal end of the stream.</summary>
    /// <param name="value">The end.</param>
    public AiStreamEvent(AiCompleted value) => (_tag, _number) = (CompletedTag, (int)value.FinishReason);

    /// <summary>Creates an event that marks the failure of the stream.</summary>
    /// <param name="value">The failure.</param>
    public AiStreamEvent(AiFailed value) => (_tag, _error) = (FailedTag, value.Error);

    /// <summary>Gets whether this has a case. It is <see langword="false"/> for <c>default</c>.</summary>
    public bool HasValue => _tag != 0;

    /// <summary>Gets whether this is the last event of a stream, which is a completed or a failed event.</summary>
    public bool IsFinal => _tag is CompletedTag or FailedTag;

    /// <summary>Gets the case as an object, which boxes it, or <see langword="null"/> when <see cref="HasValue"/> is <see langword="false"/>. Prefer <see langword="switch"/> or <c>TryGetValue</c>.</summary>
    public object? Value => _tag switch
    {
        TextTag => new AiTextDelta(_text),
        ReasoningTag => new AiReasoningDelta(_text),
        ToolCallTag => new AiToolCallDelta(_number, _id, _name, _text),
        UsageTag => _usage,
        CompletedTag => new AiCompleted((AiFinishReason)_number),
        FailedTag => new AiFailed(_error!),
        _ => null,
    };

    /// <summary>Converts a piece of text to an event.</summary>
    /// <param name="value">The delta.</param>
    public static implicit operator AiStreamEvent(AiTextDelta value) => new(value);

    /// <summary>Converts a piece of reasoning to an event.</summary>
    /// <param name="value">The delta.</param>
    public static implicit operator AiStreamEvent(AiReasoningDelta value) => new(value);

    /// <summary>Converts a piece of a tool call to an event.</summary>
    /// <param name="value">The delta.</param>
    public static implicit operator AiStreamEvent(AiToolCallDelta value) => new(value);

    /// <summary>Converts a usage to an event.</summary>
    /// <param name="value">The usage.</param>
    public static implicit operator AiStreamEvent(AiUsage value) => new(value);

    /// <summary>Converts a normal end to an event.</summary>
    /// <param name="value">The end.</param>
    public static implicit operator AiStreamEvent(AiCompleted value) => new(value);

    /// <summary>Converts a failure to an event.</summary>
    /// <param name="value">The failure.</param>
    public static implicit operator AiStreamEvent(AiFailed value) => new(value);

    /// <summary>Gets this as a piece of text.</summary>
    /// <param name="value">The case, which is <c>default</c> when this is another case.</param>
    /// <returns><see langword="true"/> when this is a text delta.</returns>
    public bool TryGetValue(out AiTextDelta value)
    {
        value = _tag == TextTag ? new AiTextDelta(_text) : default;
        return _tag == TextTag;
    }

    /// <summary>Gets this as a piece of reasoning.</summary>
    /// <param name="value">The case, which is <c>default</c> when this is another case.</param>
    /// <returns><see langword="true"/> when this is a reasoning delta.</returns>
    public bool TryGetValue(out AiReasoningDelta value)
    {
        value = _tag == ReasoningTag ? new AiReasoningDelta(_text) : default;
        return _tag == ReasoningTag;
    }

    /// <summary>Gets this as a piece of a tool call.</summary>
    /// <param name="value">The case, which is <c>default</c> when this is another case.</param>
    /// <returns><see langword="true"/> when this is a tool call delta.</returns>
    public bool TryGetValue(out AiToolCallDelta value)
    {
        value = _tag == ToolCallTag ? new AiToolCallDelta(_number, _id, _name, _text) : default;
        return _tag == ToolCallTag;
    }

    /// <summary>Gets this as a usage.</summary>
    /// <param name="value">The case, which is <c>default</c> when this is another case.</param>
    /// <returns><see langword="true"/> when this is a usage event.</returns>
    public bool TryGetValue(out AiUsage value)
    {
        value = _tag == UsageTag ? _usage : default;
        return _tag == UsageTag;
    }

    /// <summary>Gets this as a normal end.</summary>
    /// <param name="value">The case, which is <c>default</c> when this is another case.</param>
    /// <returns><see langword="true"/> when this is a completed event.</returns>
    public bool TryGetValue(out AiCompleted value)
    {
        value = _tag == CompletedTag ? new AiCompleted((AiFinishReason)_number) : default;
        return _tag == CompletedTag;
    }

    /// <summary>Gets this as a failure.</summary>
    /// <param name="value">The case, which is <c>default</c> when this is another case.</param>
    /// <returns><see langword="true"/> when this is a failed event.</returns>
    public bool TryGetValue(out AiFailed value)
    {
        value = _tag == FailedTag ? new AiFailed(_error!) : default;
        return _tag == FailedTag;
    }
}
