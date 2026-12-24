namespace Gooey.Ai;

/// <summary>A request to a model to continue a chat.</summary>
/// <param name="Model">The <see cref="AiModel.Id"/> of the model to ask.</param>
/// <param name="Messages">The messages of the chat, oldest first.</param>
public sealed record AiChatRequest(string Model, IReadOnlyList<AiChatMessage> Messages)
{
    /// <summary>Gets or sets the most tokens the model writes, or <see langword="null"/> to let the provider decide. The default is <see langword="null"/>.</summary>
    public int? MaxTokens { get; init; }

    /// <summary>Gets or sets how random the reply is, from 0 for the most predictable, or <see langword="null"/> to let the provider decide. The default is <see langword="null"/>.</summary>
    public float? Temperature { get; init; }

    /// <summary>Gets or sets the format the reply must have, such as a JSON Schema, or <see langword="null"/> for free text. The default is <see langword="null"/>.</summary>
    public AiResponseFormat? ResponseFormat { get; init; }

    /// <summary>Gets or sets the settings that only some providers understand. A provider ignores the options of other providers. The default is an empty list.</summary>
    public IReadOnlyList<IAiRequestOptions> Options { get; init; } = [];

    /// <summary>Gets the first of <see cref="Options"/> that is a <typeparamref name="T"/>.</summary>
    /// <typeparam name="T">The options type of a provider.</typeparam>
    /// <returns>The options, or <see langword="null"/> when the request carries none of that type.</returns>
    public T? GetOptions<T>()
        where T : class, IAiRequestOptions
    {
        foreach (var options in Options)
        {
            if (options is T match)
                return match;
        }

        return null;
    }
}
