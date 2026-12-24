using Gooey.Ai;

/// <summary>Tests the AI provider registry through the public API, with a fake provider.</summary>
public sealed class AiProviderRegistryTests
{
    /// <summary>Checks that a registered provider is returned by its ID.</summary>
    [Test]
    public async Task A_registered_provider_is_returned_by_id()
    {
        var registry = new AiProviderRegistry();
        var fake = new FakeProvider("fake");
        registry.Register(fake);

        var found = registry.Get<IAiProvider>("fake");

        await Assert.That(found).IsSameReferenceAs(fake);
    }

    /// <summary>Checks that IDs are compared without regard to case.</summary>
    [Test]
    public async Task Ids_are_compared_without_regard_to_case()
    {
        var registry = new AiProviderRegistry();
        var fake = new FakeProvider("OpenRouter");
        registry.Register(fake);

        var found = registry.TryGet<IAiProvider>("openrouter", out var provider);

        await Assert.That(found).IsTrue();
        await Assert.That(provider).IsSameReferenceAs(fake);
    }

    /// <summary>Checks that a provider is returned as a capability it implements.</summary>
    [Test]
    public async Task A_provider_is_returned_as_a_capability_it_implements()
    {
        var registry = new AiProviderRegistry();
        registry.Register(new FakeProvider("fake"));

        var shouter = registry.Get<IShoutProvider>("fake");

        await Assert.That(shouter.Shout("hi")).IsEqualTo("HI");
    }

    /// <summary>Checks that asking for an unknown ID throws and lists the IDs that exist.</summary>
    [Test]
    public async Task Getting_an_unknown_provider_throws_and_lists_the_registered_ids()
    {
        var registry = new AiProviderRegistry();
        registry.Register(new FakeProvider("beta"));
        registry.Register(new FakeProvider("alpha"));

        var error = Assert.Throws<KeyNotFoundException>(() => registry.Get<IAiProvider>("missing"));

        await Assert.That(error.Message).Contains("'missing'").And.Contains("alpha, beta");
    }

    /// <summary>Checks that asking for a capability the provider lacks throws, and names both.</summary>
    [Test]
    public async Task Getting_a_capability_the_provider_lacks_throws_and_names_both()
    {
        var registry = new AiProviderRegistry();
        registry.Register(new PlainProvider("plain"));

        var error = Assert.Throws<InvalidOperationException>(() => registry.Get<IShoutProvider>("plain"));

        await Assert.That(error.Message).Contains("'plain'").And.Contains(nameof(IShoutProvider));
    }

    /// <summary>Checks that the non-throwing lookup returns false for a missing provider and for a missing capability.</summary>
    [Test]
    public async Task Trying_to_get_a_missing_provider_or_capability_returns_false()
    {
        var registry = new AiProviderRegistry();
        registry.Register(new PlainProvider("plain"));

        var missing = registry.TryGet<IAiProvider>("other", out var none);
        var lacking = registry.TryGet<IShoutProvider>("plain", out var also);

        await Assert.That((missing, lacking)).IsEqualTo((false, false));
        await Assert.That(none).IsNull();
        await Assert.That(also).IsNull();
    }

    /// <summary>Checks that a second provider with the same ID is refused.</summary>
    [Test]
    public async Task Registering_a_duplicate_id_throws()
    {
        var registry = new AiProviderRegistry();
        registry.Register(new FakeProvider("fake"));

        var error = Assert.Throws<ArgumentException>(() => registry.Register(new FakeProvider("FAKE")));

        await Assert.That(error.Message).Contains("already registered");
    }

    /// <summary>Checks that the registry lists what is registered.</summary>
    [Test]
    public async Task Providers_lists_what_is_registered()
    {
        var registry = new AiProviderRegistry();
        registry.Register(new FakeProvider("a"));
        registry.Register(new FakeProvider("b"));

        var ids = registry.GetProviders().Select(static provider => provider.Id).Order().ToArray();

        await Assert.That(string.Join(",", ids)).IsEqualTo("a,b");
    }

    /// <summary>Checks that a provider lists its models with their capability flags.</summary>
    [Test]
    public async Task A_provider_lists_models_with_their_capabilities()
    {
        var registry = new AiProviderRegistry();
        registry.Register(new FakeProvider("fake"));

        var models = await registry.Get<IAiProvider>("fake").ListModelsAsync();

        await Assert.That(models.Count).IsEqualTo(1);
        await Assert.That(models[0].Supports(AiCapabilities.Streaming | AiCapabilities.Tools)).IsTrue();
        await Assert.That(models[0].Supports(AiCapabilities.Vision)).IsFalse();
    }

    /// <summary>Checks that the error kinds the spec lists all exist.</summary>
    [Test]
    public async Task Every_error_kind_of_the_spec_exists()
    {
        var names = string.Join(",", Enum.GetNames<AiErrorKind>().Order());

        await Assert.That(names).IsEqualTo("Authentication,Cancelled,ContentBlocked,ContextTooLong,InvalidRequest,InvalidResponse,ProviderUnavailable,QuotaExceeded,RateLimited,Timeout,Unknown");
    }

    /// <summary>Checks that a normalized error carries the provider's own code and the retry delay.</summary>
    [Test]
    public async Task An_error_carries_the_provider_code_and_the_retry_delay()
    {
        var error = new AiError(AiErrorKind.RateLimited, "Slow down.", "rate_limit_exceeded", TimeSpan.FromSeconds(7));

        await Assert.That((error.Kind, error.ProviderCode, error.RetryAfter)).IsEqualTo((AiErrorKind.RateLimited, "rate_limit_exceeded", (TimeSpan?)TimeSpan.FromSeconds(7)));
    }

    /// <summary>A provider that implements only the base interface.</summary>
    /// <param name="id">The provider ID.</param>
    private class PlainProvider(string id) : IAiProvider
    {
        /// <inheritdoc/>
        public string Id => id;

        /// <inheritdoc/>
        public string DisplayName => "Fake " + id;

        /// <inheritdoc/>
        public ValueTask<IReadOnlyList<AiModel>> ListModelsAsync(CancellationToken cancellationToken = default) =>
            ValueTask.FromResult<IReadOnlyList<AiModel>>([new AiModel("fake-model", "Fake model", AiCapabilities.Streaming | AiCapabilities.Tools)]);
    }

    /// <summary>A provider that also offers the shout capability.</summary>
    /// <param name="id">The provider ID.</param>
    private sealed class FakeProvider(string id) : PlainProvider(id), IShoutProvider
    {
        /// <inheritdoc/>
        public string Shout(string text) => text.ToUpperInvariant();
    }

    /// <summary>A capability that a provider may offer.</summary>
    private interface IShoutProvider : IAiProvider
    {
        /// <summary>Returns the text in capitals.</summary>
        /// <param name="text">The text.</param>
        /// <returns>The shouted text.</returns>
        public string Shout(string text);
    }
}
