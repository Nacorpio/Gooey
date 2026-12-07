namespace Gooey.Ai;

/// <summary>What a model can do, so a UI can disable what a model cannot.</summary>
[Flags]
public enum AiCapabilities
{
    /// <summary>The model does none of the listed things.</summary>
    None = 0,

    /// <summary>The model can stream its response as it is generated.</summary>
    Streaming = 1,

    /// <summary>The model can call tools.</summary>
    Tools = 1 << 1,

    /// <summary>The model can return output that follows a JSON Schema.</summary>
    StructuredOutput = 1 << 2,

    /// <summary>The model accepts images as input.</summary>
    Vision = 1 << 3,

    /// <summary>The model can reason before it answers.</summary>
    Reasoning = 1 << 4,

    /// <summary>The model makes typed decisions with probabilities.</summary>
    Decisions = 1 << 5,

    /// <summary>The model turns text into vectors.</summary>
    Embeddings = 1 << 6,
}
