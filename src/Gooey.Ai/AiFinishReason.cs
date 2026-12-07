namespace Gooey.Ai;

/// <summary>Why a model stopped writing.</summary>
public enum AiFinishReason
{
    /// <summary>The provider gave a reason that has no other value here.</summary>
    Unknown,

    /// <summary>The model reached the end of its reply.</summary>
    Stop,

    /// <summary>The reply reached the token limit and was cut short.</summary>
    Length,

    /// <summary>The model stopped to call one or more tools.</summary>
    ToolCalls,

    /// <summary>The provider cut the reply short because of its content.</summary>
    ContentFilter,

    /// <summary>The model failed while it wrote.</summary>
    Error,
}
