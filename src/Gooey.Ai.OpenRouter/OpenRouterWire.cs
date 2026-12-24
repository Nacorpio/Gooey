using System.Text.Json;
using System.Text.Json.Serialization;

namespace Gooey.Ai.OpenRouter;

/// <summary>The body of a chat completions request.</summary>
internal sealed class WireChatRequest
{
    /// <summary>Gets or sets the <c>model</c> field.</summary>
    public string Model { get; set; } = "";

    /// <summary>Gets or sets the <c>messages</c> field.</summary>
    public List<WireMessage> Messages { get; set; } = [];

    /// <summary>Gets or sets the <c>max_tokens</c> field.</summary>
    public int? MaxTokens { get; set; }

    /// <summary>Gets or sets the <c>temperature</c> field.</summary>
    public float? Temperature { get; set; }

    /// <summary>Gets or sets the <c>models</c> field.</summary>
    public List<string>? Models { get; set; }

    /// <summary>Gets or sets the <c>provider</c> field.</summary>
    public WireRouting? Provider { get; set; }

    /// <summary>Gets or sets the <c>reasoning</c> field.</summary>
    public WireReasoning? Reasoning { get; set; }

    /// <summary>Gets or sets the <c>stream</c> field.</summary>
    public bool? Stream { get; set; }

    /// <summary>Gets or sets the <c>session_id</c> field.</summary>
    public string? SessionId { get; set; }

    /// <summary>Gets or sets the <c>response_format</c> field.</summary>
    public WireResponseFormat? ResponseFormat { get; set; }
}

/// <summary>The <c>response_format</c> object of a request.</summary>
internal sealed class WireResponseFormat
{
    /// <summary>Gets or sets the <c>type</c> field.</summary>
    public string Type { get; set; } = "json_schema";

    /// <summary>Gets or sets the <c>json_schema</c> field.</summary>
    public WireJsonSchema? JsonSchema { get; set; }
}

/// <summary>The <c>json_schema</c> object of a response format.</summary>
internal sealed class WireJsonSchema
{
    /// <summary>Gets or sets the <c>name</c> field.</summary>
    public string Name { get; set; } = "";

    /// <summary>Gets or sets the <c>strict</c> field.</summary>
    public bool Strict { get; set; }

    /// <summary>Gets or sets the <c>schema</c> field.</summary>
    public JsonElement Schema { get; set; }
}

/// <summary>One message of a request or a response.</summary>
internal sealed class WireMessage
{
    /// <summary>Gets or sets the <c>role</c> field.</summary>
    public string Role { get; set; } = "";

    /// <summary>Gets or sets the <c>content</c> field.</summary>
    public string? Content { get; set; }
}

/// <summary>The <c>provider</c> object of a request.</summary>
internal sealed class WireRouting
{
    /// <summary>Gets or sets the <c>order</c> field.</summary>
    public List<string>? Order { get; set; }

    /// <summary>Gets or sets the <c>only</c> field.</summary>
    public List<string>? Only { get; set; }

    /// <summary>Gets or sets the <c>ignore</c> field.</summary>
    public List<string>? Ignore { get; set; }

    /// <summary>Gets or sets the <c>allow_fallbacks</c> field.</summary>
    public bool? AllowFallbacks { get; set; }

    /// <summary>Gets or sets the <c>require_parameters</c> field.</summary>
    public bool? RequireParameters { get; set; }

    /// <summary>Gets or sets the <c>zdr</c> field.</summary>
    public bool? Zdr { get; set; }

    /// <summary>Gets or sets the <c>sort</c> field.</summary>
    public string? Sort { get; set; }
}

/// <summary>The <c>reasoning</c> object of a request.</summary>
internal sealed class WireReasoning
{
    /// <summary>Gets or sets the <c>effort</c> field.</summary>
    public string? Effort { get; set; }
}

/// <summary>The body of a chat completions response.</summary>
internal sealed class WireChatResponse
{
    /// <summary>Gets or sets the <c>id</c> field.</summary>
    public string? Id { get; set; }

    /// <summary>Gets or sets the <c>model</c> field.</summary>
    public string? Model { get; set; }

    /// <summary>Gets or sets the <c>choices</c> field.</summary>
    public List<WireChoice>? Choices { get; set; }

    /// <summary>Gets or sets the <c>usage</c> field.</summary>
    public WireUsage? Usage { get; set; }

    /// <summary>Gets or sets the <c>error</c> field.</summary>
    public WireError? Error { get; set; }
}

/// <summary>One choice of a response.</summary>
internal sealed class WireChoice
{
    /// <summary>Gets or sets the <c>message</c> field.</summary>
    public WireMessage? Message { get; set; }

    /// <summary>Gets or sets the <c>finish_reason</c> field.</summary>
    public string? FinishReason { get; set; }
}

/// <summary>The <c>usage</c> object of a response.</summary>
internal sealed class WireUsage
{
    /// <summary>Gets or sets the <c>prompt_tokens</c> field.</summary>
    public int PromptTokens { get; set; }

    /// <summary>Gets or sets the <c>completion_tokens</c> field.</summary>
    public int CompletionTokens { get; set; }

    /// <summary>Gets or sets the <c>prompt_tokens_details</c> field.</summary>
    public WirePromptDetails? PromptTokensDetails { get; set; }

    /// <summary>Gets or sets the <c>completion_tokens_details</c> field.</summary>
    public WireCompletionDetails? CompletionTokensDetails { get; set; }

    /// <summary>Gets or sets the <c>cost</c> field.</summary>
    public decimal? Cost { get; set; }
}

/// <summary>The <c>prompt_tokens_details</c> object of a response.</summary>
internal sealed class WirePromptDetails
{
    /// <summary>Gets or sets the <c>cached_tokens</c> field.</summary>
    public int? CachedTokens { get; set; }
}

/// <summary>The <c>completion_tokens_details</c> object of a response.</summary>
internal sealed class WireCompletionDetails
{
    /// <summary>Gets or sets the <c>reasoning_tokens</c> field.</summary>
    public int? ReasoningTokens { get; set; }
}

/// <summary>The body of an error response, or the <c>error</c> field of a response.</summary>
internal sealed class WireError
{
    /// <summary>Gets or sets the <c>code</c> field.</summary>
    public JsonElement? Code { get; set; }

    /// <summary>Gets or sets the <c>message</c> field.</summary>
    public string? Message { get; set; }

    /// <summary>Gets or sets the <c>metadata</c> field.</summary>
    public WireErrorMetadata? Metadata { get; set; }
}

/// <summary>The <c>metadata</c> of an error.</summary>
internal sealed class WireErrorMetadata
{
    /// <summary>Gets or sets the <c>error_type</c> field.</summary>
    public string? ErrorType { get; set; }
}

/// <summary>The envelope of an error response.</summary>
internal sealed class WireErrorEnvelope
{
    /// <summary>Gets or sets the <c>error</c> field.</summary>
    public WireError? Error { get; set; }
}

/// <summary>The body of a models response.</summary>
internal sealed class WireModelList
{
    /// <summary>Gets or sets the <c>data</c> field.</summary>
    public List<WireModel>? Data { get; set; }
}

/// <summary>One model of a models response.</summary>
internal sealed class WireModel
{
    /// <summary>Gets or sets the <c>id</c> field.</summary>
    public string Id { get; set; } = "";

    /// <summary>Gets or sets the <c>name</c> field.</summary>
    public string? Name { get; set; }

    /// <summary>Gets or sets the <c>context_length</c> field.</summary>
    public int? ContextLength { get; set; }

    /// <summary>Gets or sets the <c>top_provider</c> field.</summary>
    public WireTopProvider? TopProvider { get; set; }

    /// <summary>Gets or sets the <c>architecture</c> field.</summary>
    public WireArchitecture? Architecture { get; set; }

    /// <summary>Gets or sets the <c>pricing</c> field.</summary>
    public WirePricing? Pricing { get; set; }

    /// <summary>Gets or sets the <c>supported_parameters</c> field.</summary>
    public List<string>? SupportedParameters { get; set; }
}

/// <summary>The <c>architecture</c> object of a model.</summary>
internal sealed class WireArchitecture
{
    /// <summary>Gets or sets the <c>input_modalities</c> field.</summary>
    public List<string>? InputModalities { get; set; }

    /// <summary>Gets or sets the <c>output_modalities</c> field.</summary>
    public List<string>? OutputModalities { get; set; }
}

/// <summary>The <c>pricing</c> object of a model, whose prices are decimal texts in US dollars per token.</summary>
internal sealed class WirePricing
{
    /// <summary>Gets or sets the <c>prompt</c> field.</summary>
    public string? Prompt { get; set; }

    /// <summary>Gets or sets the <c>completion</c> field.</summary>
    public string? Completion { get; set; }

    /// <summary>Gets or sets the <c>input_cache_read</c> field.</summary>
    public string? InputCacheRead { get; set; }
}

/// <summary>The <c>top_provider</c> object of a model.</summary>
internal sealed class WireTopProvider
{
    /// <summary>Gets or sets the <c>max_completion_tokens</c> field.</summary>
    public int? MaxCompletionTokens { get; set; }
}

/// <summary>The source-generated JSON metadata of the wire types, so no reflection is needed.</summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(WireChatRequest))]
[JsonSerializable(typeof(WireChatResponse))]
[JsonSerializable(typeof(WireErrorEnvelope))]
[JsonSerializable(typeof(WireError))]
[JsonSerializable(typeof(WireModelList))]
internal sealed partial class OpenRouterJsonContext : JsonSerializerContext;
