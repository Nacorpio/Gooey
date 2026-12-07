using System.Net;
using System.Text;
using Gooey.Ai;
using Gooey.Ai.OpenRouter;
using Gooey.Testing;

/// <summary>Tests the model catalog of the OpenRouter provider against a recorded catalog response, so no network or key is needed.</summary>
public sealed class OpenRouterCatalogTests
{
    /// <summary>A recorded catalog with a model that can do everything, a text model, a model with dynamic prices, a free model and an image model.</summary>
    private const string Catalog = """
        {"data":[
          {"id":"anthropic/claude-sonnet","canonical_slug":"anthropic/claude-sonnet","name":"Anthropic: Claude Sonnet","context_length":200000,
           "architecture":{"input_modalities":["text","image","file"],"output_modalities":["text"],"tokenizer":"Claude"},
           "pricing":{"prompt":"0.000003","completion":"0.000015","request":"0","image":"0.0048","input_cache_read":"0.0000003"},
           "top_provider":{"context_length":200000,"max_completion_tokens":64000,"is_moderated":true},
           "supported_parameters":["max_tokens","temperature","tools","tool_choice","structured_outputs","response_format","reasoning","include_reasoning"]},
          {"id":"meta/plain-8b","name":"Meta: Plain 8B","context_length":8192,
           "architecture":{"input_modalities":["text"],"output_modalities":["text"]},
           "pricing":{"prompt":"0.00000005","completion":"0.0000002"},
           "top_provider":{"max_completion_tokens":null},
           "supported_parameters":["max_tokens","temperature","response_format"]},
          {"id":"openrouter/auto","name":"Auto Router","context_length":2000000,
           "architecture":{"input_modalities":["text","image"],"output_modalities":["text"]},
           "pricing":{"prompt":"-1","completion":"-1"},
           "supported_parameters":["tools"]},
          {"id":"vendor/free:free","name":"Vendor: Free","context_length":32768,
           "architecture":{"input_modalities":["text"],"output_modalities":["text"]},
           "pricing":{"prompt":"0","completion":"0"},
           "supported_parameters":["tools","reasoning"]},
          {"id":"google/painter","name":"Google: Painter","context_length":4096,
           "architecture":{"input_modalities":["text","image"],"output_modalities":["image","text"]},
           "pricing":{"prompt":"0.0000003","completion":"0.0000025"},
           "supported_parameters":[]},
          {"id":"x/bare"}
        ]}
        """;

    /// <summary>Gets the model with <paramref name="id"/> from <paramref name="models"/>.</summary>
    private static AiModel Find(IReadOnlyList<AiModel> models, string id) => models.Single(model => model.Id == id);

    /// <summary>Creates a provider that reads <see cref="Catalog"/> through <paramref name="handler"/>.</summary>
    private static OpenRouterProvider Provider(CountingHandler handler, TimeProvider? time = null, TimeSpan? duration = null)
    {
        var options = duration is { } cache ? new OpenRouterProviderOptions { ModelCacheDuration = cache } : null;
        return new OpenRouterProvider(new HttpClient(handler), new FakeCredentials(), options, time);
    }

    /// <summary>Checks the id, name, limits, modalities and prices of a model that has all of them.</summary>
    [Test]
    public async Task A_model_has_its_id_name_limits_modalities_and_prices_per_million_tokens()
    {
        var models = await Provider(new CountingHandler()).ListModelsAsync();

        var model = Find(models, "anthropic/claude-sonnet");
        await Assert.That(models.Count).IsEqualTo(6);
        await Assert.That(model.DisplayName).IsEqualTo("Anthropic: Claude Sonnet");
        await Assert.That(model.ContextLength).IsEqualTo(200000);
        await Assert.That(model.MaxOutputTokens).IsEqualTo(64000);
        await Assert.That(model.InputModalities).IsEqualTo(AiModalities.Text | AiModalities.Image | AiModalities.File);
        await Assert.That(model.OutputModalities).IsEqualTo(AiModalities.Text);
        await Assert.That(model.Pricing).IsEqualTo(new AiPricing(3m, 15m, 0.3m));
    }

    /// <summary>Checks that a model that supports everything has every flag.</summary>
    [Test]
    public async Task A_model_that_supports_everything_has_every_capability()
    {
        var models = await Provider(new CountingHandler()).ListModelsAsync();

        var all = AiCapabilities.Streaming | AiCapabilities.Tools | AiCapabilities.StructuredOutput | AiCapabilities.Vision | AiCapabilities.Reasoning;
        await Assert.That(Find(models, "anthropic/claude-sonnet").Supports(all)).IsTrue();
    }

    /// <summary>Checks that a plain text model has only streaming, so a UI disables the rest.</summary>
    [Test]
    public async Task A_plain_text_model_can_only_stream()
    {
        var models = await Provider(new CountingHandler()).ListModelsAsync();

        await Assert.That(Find(models, "meta/plain-8b").Capabilities).IsEqualTo(AiCapabilities.Streaming);
    }

    /// <summary>Checks each flag on its own against a model that has it and one that lacks it.</summary>
    [Test]
    [Arguments("openrouter/auto", AiCapabilities.Tools, "meta/plain-8b")]
    [Arguments("vendor/free:free", AiCapabilities.Reasoning, "openrouter/auto")]
    [Arguments("openrouter/auto", AiCapabilities.Vision, "vendor/free:free")]
    [Arguments("anthropic/claude-sonnet", AiCapabilities.StructuredOutput, "meta/plain-8b")]
    public async Task A_capability_is_set_only_for_models_that_support_it(string with, AiCapabilities capability, string without)
    {
        var models = await Provider(new CountingHandler()).ListModelsAsync();

        await Assert.That(Find(models, with).Supports(capability)).IsTrue();
        await Assert.That(Find(models, without).Supports(capability)).IsFalse();
    }

    /// <summary>Checks that the response_format parameter alone does not mean structured output, and that a model that writes no text does not stream.</summary>
    [Test]
    public async Task Json_mode_alone_is_not_structured_output_and_an_image_input_is_vision()
    {
        var models = await Provider(new CountingHandler()).ListModelsAsync();

        await Assert.That(Find(models, "meta/plain-8b").Supports(AiCapabilities.StructuredOutput)).IsFalse();
        await Assert.That(Find(models, "google/painter").OutputModalities).IsEqualTo(AiModalities.Image | AiModalities.Text);
        await Assert.That(Find(models, "google/painter").Supports(AiCapabilities.Vision)).IsTrue();
    }

    /// <summary>Checks the prices of a free model, of a model with dynamic prices and of a model with none.</summary>
    [Test]
    public async Task A_free_model_costs_nothing_and_dynamic_or_missing_prices_are_unknown()
    {
        var models = await Provider(new CountingHandler()).ListModelsAsync();

        await Assert.That(Find(models, "vendor/free:free").Pricing).IsEqualTo(new AiPricing(0m, 0m));
        await Assert.That(Find(models, "openrouter/auto").Pricing).IsNull();
        await Assert.That(Find(models, "x/bare").Pricing).IsNull();
        await Assert.That(Find(models, "x/bare").DisplayName).IsEqualTo("x/bare");
        await Assert.That(Find(models, "x/bare").Capabilities).IsEqualTo(AiCapabilities.None);
    }

    /// <summary>Checks that the catalog is read once within the cache time and again after it.</summary>
    [Test]
    public async Task The_catalog_is_read_once_within_the_cache_time_and_again_after_it()
    {
        var handler = new CountingHandler();
        var time = new ManualTimeProvider();
        var provider = Provider(handler, time, TimeSpan.FromMinutes(10));

        var first = await provider.ListModelsAsync();

        time.Advance(TimeSpan.FromMinutes(9));
        var second = await provider.ListModelsAsync();

        time.Advance(TimeSpan.FromMinutes(2));
        await provider.ListModelsAsync();

        await Assert.That(handler.Calls).IsEqualTo(2);
        await Assert.That(ReferenceEquals(first, second)).IsTrue();
    }

    /// <summary>Checks that a cache time of zero reads the catalog on every call.</summary>
    [Test]
    public async Task A_cache_time_of_zero_reads_the_catalog_every_time()
    {
        var handler = new CountingHandler();
        var provider = Provider(handler, new ManualTimeProvider(), TimeSpan.Zero);

        await provider.ListModelsAsync();
        await provider.ListModelsAsync();

        await Assert.That(handler.Calls).IsEqualTo(2);
    }

    /// <summary>Checks that clearing the cache reads the catalog again.</summary>
    [Test]
    public async Task Clearing_the_cache_reads_the_catalog_again()
    {
        var handler = new CountingHandler();
        var provider = Provider(handler, new ManualTimeProvider());

        await provider.ListModelsAsync();
        provider.ClearModelCache();
        await provider.ListModelsAsync();

        await Assert.That(handler.Calls).IsEqualTo(2);
    }

    /// <summary>Checks that a failed read is not kept.</summary>
    [Test]
    public async Task A_failed_read_is_not_cached()
    {
        var handler = new CountingHandler { Fail = true };
        var provider = Provider(handler, new ManualTimeProvider());

        await Assert.ThrowsAsync<AiException>(async () => await provider.ListModelsAsync());
        handler.Fail = false;
        var models = await provider.ListModelsAsync();

        await Assert.That(models.Count).IsEqualTo(6);
        await Assert.That(handler.Calls).IsEqualTo(2);
    }

    /// <summary>Checks that a read that was already running does not bring back the list that was cleared.</summary>
    [Test]
    public async Task A_read_that_began_before_a_clear_is_not_kept()
    {
        var handler = new CountingHandler { Delay = TimeSpan.FromMilliseconds(100) };
        var provider = Provider(handler, new ManualTimeProvider());

        var running = provider.ListModelsAsync().AsTask();
        await Task.Delay(20);
        provider.ClearModelCache();
        await running;
        await provider.ListModelsAsync();

        await Assert.That(handler.Calls).IsEqualTo(2);
    }

    /// <summary>Checks that the list a caller gets cannot be changed into the cached list.</summary>
    [Test]
    public async Task The_list_cannot_be_changed_through_a_cast()
    {
        var models = await Provider(new CountingHandler()).ListModelsAsync();

        await Assert.That(models is AiModel[]).IsFalse();
    }

    /// <summary>Checks that calls that overlap share one read.</summary>
    [Test]
    public async Task Calls_that_overlap_share_one_read()
    {
        var handler = new CountingHandler { Delay = TimeSpan.FromMilliseconds(50) };
        var provider = Provider(handler, new ManualTimeProvider());

        var all = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => provider.ListModelsAsync().AsTask()));

        await Assert.That(handler.Calls).IsEqualTo(1);
        await Assert.That(all.All(static models => models.Count == 6)).IsTrue();
    }

    /// <summary>A Credential Source with one fixed key.</summary>
    private sealed class FakeCredentials : ICredentialSource
    {
        /// <inheritdoc/>
        public ValueTask<AiApiKey?> GetKeyAsync(string providerId, CancellationToken cancellationToken = default) => ValueTask.FromResult<AiApiKey?>(new AiApiKey("sk-or-v1-test"));
    }

    /// <summary>An HTTP handler that answers with the recorded catalog and counts the requests.</summary>
    private sealed class CountingHandler : HttpMessageHandler
    {
        /// <summary>The number of requests received.</summary>
        private int _calls;

        /// <summary>Gets the number of requests received.</summary>
        public int Calls => Volatile.Read(ref _calls);

        /// <summary>Gets or sets whether the handler answers with an error instead of the catalog.</summary>
        public bool Fail { get; set; }

        /// <summary>Gets or sets how long an answer takes.</summary>
        public TimeSpan Delay { get; init; }

        /// <inheritdoc/>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _calls);
            if (Delay > TimeSpan.Zero)
                await Task.Delay(Delay, cancellationToken);

            return Fail
                ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) { Content = new StringContent("""{"error":{"code":503,"message":"Down"}}""") }
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Catalog, Encoding.UTF8, "application/json") };
        }
    }
}
