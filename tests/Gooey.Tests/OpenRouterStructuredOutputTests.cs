using System.Net;
using System.Text;
using System.Text.Json;
using Gooey.Ai;
using Gooey.Ai.OpenRouter;

/// <summary>Tests structured output through the OpenRouter provider and the JSON Schema check, against fake HTTP bodies.</summary>
public sealed class OpenRouterStructuredOutputTests
{
    /// <summary>A schema for an object with a required string and an optional integer.</summary>
    private const string Schema = """
        {"type":"object","properties":{"city":{"type":"string"},"days":{"type":"integer","minimum":1}},"required":["city"],"additionalProperties":false}
        """;

    /// <summary>A catalog with one model that supports structured output and one that does not.</summary>
    private const string Catalog = """
        {"data":[
          {"id":"vendor/structured","name":"Structured","context_length":8000,"supported_parameters":["structured_outputs","max_tokens"]},
          {"id":"vendor/plain","name":"Plain","context_length":8000,"supported_parameters":["max_tokens"]}]}
        """;

    /// <summary>Creates a request for <paramref name="model"/> that asks for the schema.</summary>
    private static AiChatRequest Request(string model = "vendor/structured") => new(model, [AiChatMessage.User("Where?")])
    {
        ResponseFormat = AiResponseFormat.JsonSchema("weather", Schema),
    };

    /// <summary>Creates a chat reply whose message content is <paramref name="content"/>.</summary>
    private static string Reply(string content, string finish = "stop")
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            writer.WriteString("id", "gen-1");
            writer.WriteString("model", "vendor/structured");
            writer.WriteStartArray("choices");
            writer.WriteStartObject();
            writer.WriteString("finish_reason", finish);
            writer.WriteStartObject("message");
            writer.WriteString("role", "assistant");
            writer.WriteString("content", content);
            writer.WriteEndObject();
            writer.WriteEndObject();
            writer.WriteEndArray();
            writer.WriteStartObject("usage");
            writer.WriteNumber("prompt_tokens", 3);
            writer.WriteNumber("completion_tokens", 4);
            writer.WriteEndObject();
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>Creates a provider that answers the catalog and chat requests.</summary>
    private static (OpenRouterProvider Provider, Handler Handler) Create(string chatBody)
    {
        var handler = new Handler(chatBody);
        return (new OpenRouterProvider(new HttpClient(handler), new Credentials()), handler);
    }

    /// <summary>Checks the form of <c>response_format</c> that OpenRouter expects.</summary>
    [Test]
    public async Task The_schema_is_sent_as_a_json_schema_response_format_that_requires_parameters()
    {
        var (provider, handler) = Create(Reply("""{"city":"Oslo"}"""));

        await provider.CompleteAsync(Request());

        using var body = JsonDocument.Parse(handler.ChatBody!);
        var format = body.RootElement.GetProperty("response_format");
        await Assert.That(format.GetProperty("type").GetString()).IsEqualTo("json_schema");
        await Assert.That(format.GetProperty("json_schema").GetProperty("name").GetString()).IsEqualTo("weather");
        await Assert.That(format.GetProperty("json_schema").GetProperty("strict").GetBoolean()).IsTrue();
        await Assert.That(format.GetProperty("json_schema").GetProperty("schema").GetProperty("required")[0].GetString()).IsEqualTo("city");
        await Assert.That(body.RootElement.GetProperty("provider").GetProperty("require_parameters").GetBoolean()).IsTrue();
    }

    /// <summary>Checks that a request without a format carries none.</summary>
    [Test]
    public async Task A_request_without_a_response_format_sends_none_and_makes_no_catalog_request()
    {
        var (provider, handler) = Create(Reply("hi"));

        await provider.CompleteAsync(new AiChatRequest("vendor/plain", [AiChatMessage.User("Hi")]));

        using var body = JsonDocument.Parse(handler.ChatBody!);
        await Assert.That(body.RootElement.TryGetProperty("response_format", out _)).IsFalse();
        await Assert.That(handler.CatalogCalls).IsEqualTo(0);
    }

    /// <summary>Checks that a matching reply is returned unchanged.</summary>
    [Test]
    public async Task Output_that_matches_the_schema_is_returned()
    {
        var (provider, _) = Create(Reply("""{"city":"Oslo","days":3}"""));

        var response = await provider.CompleteAsync(Request());

        await Assert.That(response.Text).IsEqualTo("""{"city":"Oslo","days":3}""");
    }

    /// <summary>Checks that a reply that breaks the schema is an invalid-response error with the reason.</summary>
    [Test]
    [Arguments("""{"days":3}""", "city")]
    [Arguments("""{"city":5}""", "$.city")]
    [Arguments("""{"city":"Oslo","days":0}""", "minimum")]
    [Arguments("""{"city":"Oslo","extra":1}""", "$.extra")]
    [Arguments("not json", "not valid JSON")]
    public async Task Output_that_does_not_match_the_schema_is_an_invalid_response_with_the_reason(string content, string reasonPart)
    {
        var (provider, _) = Create(Reply(content));

        var failure = await Assert.ThrowsAsync<AiException>(async () => await provider.CompleteAsync(Request()));

        await Assert.That(failure!.Error.Kind).IsEqualTo(AiErrorKind.InvalidResponse);
        await Assert.That(failure.Error.Message).Contains(reasonPart);
    }

    /// <summary>Checks that a model without structured output is rejected before the chat request is sent.</summary>
    [Test]
    public async Task A_model_without_structured_output_is_rejected_before_the_request_is_sent()
    {
        var (provider, handler) = Create(Reply("""{"city":"Oslo"}"""));

        var failure = await Assert.ThrowsAsync<AiException>(async () => await provider.CompleteAsync(Request("vendor/plain")));

        await Assert.That(failure!.Error.Kind).IsEqualTo(AiErrorKind.InvalidRequest);
        await Assert.That(failure.Error.Message).Contains("vendor/plain");
        await Assert.That(handler.ChatCalls).IsEqualTo(0);
    }

    /// <summary>Checks that a model the catalog does not list is let through.</summary>
    [Test]
    public async Task A_model_that_the_catalog_does_not_list_is_let_through()
    {
        var (provider, handler) = Create(Reply("""{"city":"Oslo"}"""));

        await provider.CompleteAsync(Request("vendor/new"));

        await Assert.That(handler.ChatCalls).IsEqualTo(1);
    }

    /// <summary>Checks the schema keywords of the validator directly.</summary>
    [Test]
    [Arguments("""{"type":"string","enum":["a","b"]}""", "\"a\"", true)]
    [Arguments("""{"type":"string","enum":["a","b"]}""", "\"c\"", false)]
    [Arguments("""{"type":["string","null"]}""", "null", true)]
    [Arguments("""{"type":"integer"}""", "2.0", true)]
    [Arguments("""{"type":"integer"}""", "2.5", false)]
    [Arguments("""{"type":"array","items":{"type":"number"},"minItems":1,"maxItems":2}""", "[1,2]", true)]
    [Arguments("""{"type":"array","items":{"type":"number"},"minItems":1,"maxItems":2}""", "[1,2,3]", false)]
    [Arguments("""{"type":"array","items":{"type":"number"}}""", "[1,\"x\"]", false)]
    [Arguments("""{"type":"string","minLength":2,"maxLength":3}""", "\"abcd\"", false)]
    [Arguments("""{"anyOf":[{"type":"string"},{"type":"integer"}]}""", "3", true)]
    [Arguments("""{"anyOf":[{"type":"string"},{"type":"integer"}]}""", "true", false)]
    [Arguments("""{"oneOf":[{"type":"number"},{"type":"integer"}]}""", "3", false)]
    [Arguments("""{"const":{"a":1}}""", """{"a":1}""", true)]
    [Arguments("""{"$ref":"#/$defs/n","$defs":{"n":{"type":"number","maximum":5}}}""", "6", false)]
    [Arguments("""{"$ref":"#/$defs/n","$defs":{"n":{"type":"number","maximum":5}}}""", "4", true)]
    [Arguments("""{"$ref":"#/$defs/loop","$defs":{"loop":{"$ref":"#/$defs/loop"}}}""", "1", false)]
    public async Task The_validator_checks_the_documented_keywords(string schema, string value, bool valid)
    {
        var format = AiResponseFormat.JsonSchema("t", schema);

        var result = format.TryValidate(value, out var reason);

        await Assert.That(result).IsEqualTo(valid);
        await Assert.That(reason is null).IsEqualTo(valid);
    }

    /// <summary>Checks that a schema that is not JSON is rejected when the format is made.</summary>
    [Test]
    public async Task A_schema_that_is_not_a_json_object_is_rejected_when_the_format_is_made()
    {
        await Assert.That(() => AiResponseFormat.JsonSchema("t", "{")).Throws<ArgumentException>();
        await Assert.That(() => AiResponseFormat.JsonSchema("t", "[1]")).Throws<ArgumentException>();
    }

    /// <summary>A credential source with a fixed key.</summary>
    private sealed class Credentials : ICredentialSource
    {
        /// <inheritdoc/>
        public ValueTask<AiApiKey?> GetKeyAsync(string providerId, CancellationToken cancellationToken = default) => ValueTask.FromResult<AiApiKey?>(new AiApiKey("sk-or-v1-TEST"));
    }

    /// <summary>A handler that answers the catalog and the chat completions.</summary>
    private sealed class Handler(string chatBody) : HttpMessageHandler
    {
        /// <summary>Gets the number of catalog requests.</summary>
        public int CatalogCalls { get; private set; }

        /// <summary>Gets the number of chat requests.</summary>
        public int ChatCalls { get; private set; }

        /// <summary>Gets the body of the last chat request.</summary>
        public string? ChatBody { get; private set; }

        /// <inheritdoc/>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string body;
            if (request.RequestUri!.AbsolutePath.EndsWith("/models", StringComparison.Ordinal))
            {
                CatalogCalls++;
                body = Catalog;
            }
            else
            {
                ChatCalls++;
                ChatBody = await request.Content!.ReadAsStringAsync(cancellationToken);
                body = chatBody;
            }

            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }
}
