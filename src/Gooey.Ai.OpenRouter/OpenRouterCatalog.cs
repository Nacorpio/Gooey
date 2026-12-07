using System.Globalization;

namespace Gooey.Ai.OpenRouter;

/// <summary>Turns the models of the OpenRouter catalog into <see cref="AiModel"/> values.</summary>
internal static class OpenRouterCatalog
{
    /// <summary>The number of tokens that a price is given for.</summary>
    private const decimal TokensPerMillion = 1_000_000m;

    /// <summary>Converts one model of the catalog.</summary>
    /// <param name="wire">The model as OpenRouter lists it.</param>
    /// <returns>The model.</returns>
    public static AiModel ToModel(WireModel wire)
    {
        var input = Modalities(wire.Architecture?.InputModalities);
        var output = Modalities(wire.Architecture?.OutputModalities);
        var capabilities = AiCapabilities.None;

        // Every model OpenRouter lists as writing text can be streamed.
        if ((output & AiModalities.Text) != 0)
            capabilities |= AiCapabilities.Streaming;

        if ((input & AiModalities.Image) != 0)
            capabilities |= AiCapabilities.Vision;

        foreach (var parameter in wire.SupportedParameters ?? [])
        {
            capabilities |= parameter switch
            {
                "tools" => AiCapabilities.Tools,
                "structured_outputs" => AiCapabilities.StructuredOutput,
                "reasoning" => AiCapabilities.Reasoning,
                _ => AiCapabilities.None,
            };
        }

        return new AiModel(wire.Id, wire.Name ?? wire.Id, capabilities, wire.ContextLength, wire.TopProvider?.MaxCompletionTokens)
        {
            InputModalities = input,
            OutputModalities = output,
            Pricing = Pricing(wire.Pricing),
        };
    }

    /// <summary>Converts the names of modalities.</summary>
    /// <param name="names">The names, such as <c>text</c> and <c>image</c>, or <see langword="null"/>.</param>
    /// <returns>The modalities. A name that is not known is ignored.</returns>
    private static AiModalities Modalities(List<string>? names)
    {
        var result = AiModalities.None;
        foreach (var name in names ?? [])
        {
            result |= name switch
            {
                "text" => AiModalities.Text,
                "image" => AiModalities.Image,
                "audio" => AiModalities.Audio,
                "video" => AiModalities.Video,
                "file" => AiModalities.File,
                _ => AiModalities.None,
            };
        }

        return result;
    }

    /// <summary>Converts the prices of a model, which OpenRouter gives per token.</summary>
    /// <param name="wire">The prices, or <see langword="null"/>.</param>
    /// <returns>The prices per million tokens, or <see langword="null"/> when the input or output price is missing or negative, as it is for models whose price depends on the host.</returns>
    private static AiPricing? Pricing(WirePricing? wire)
    {
        if (Price(wire?.Prompt) is not { } input || Price(wire?.Completion) is not { } output)
            return null;

        return new AiPricing(input, output, Price(wire?.InputCacheRead));
    }

    /// <summary>Reads one price and converts it to a price per million tokens.</summary>
    /// <param name="text">The price per token as text, or <see langword="null"/>.</param>
    /// <returns>The price per million tokens, or <see langword="null"/> when there is no valid price.</returns>
    private static decimal? Price(string? text)
        => decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var perToken) && perToken >= 0m
            ? perToken * TokensPerMillion
            : null;
}
