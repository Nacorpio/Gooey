namespace Gooey.Ai;

/// <summary>The complete reply of a model to an <see cref="AiChatRequest"/>.</summary>
/// <param name="Text">The text the model wrote. It is empty when the model wrote none, for example when it stopped to call a tool.</param>
/// <param name="FinishReason">Why the model stopped.</param>
/// <param name="Usage">The tokens and cost of the request.</param>
/// <param name="Model">The <see cref="AiModel.Id"/> of the model that answered, which can differ from the one asked for when the provider falls back.</param>
/// <param name="Id">The provider's identifier of the request, or <see langword="null"/> when it gave none.</param>
public sealed record AiChatResponse(
    string Text,
    AiFinishReason FinishReason,
    AiUsage Usage,
    string Model,
    string? Id = null);
