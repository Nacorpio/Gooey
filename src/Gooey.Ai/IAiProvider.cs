namespace Gooey.Ai;

/// <summary>A service that runs AI models, such as OpenRouter or System One.</summary>
/// <remarks>
/// <para>This is the base every provider implements. What a provider can do is added by implementing capability interfaces on the same object, and callers ask the <see cref="AiProviderRegistry"/> for the capability they need instead of casting.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var registry = new AiProviderRegistry();
/// registry.Register(new MyProvider());
/// var provider = registry.Get&lt;IAiProvider&gt;("my-provider");
/// var models = await provider.ListModelsAsync();
/// </code>
/// </example>
public interface IAiProvider
{
    /// <summary>Gets the stable identifier of the provider, for example <c>openrouter</c>. It is compared without regard to case.</summary>
    public string Id { get; }

    /// <summary>Gets the name shown to users.</summary>
    public string DisplayName { get; }

    /// <summary>Lists the models this provider offers, with what each one can do.</summary>
    /// <param name="cancellationToken">A token that cancels the request.</param>
    /// <returns>The models, in the order the provider lists them.</returns>
    public ValueTask<IReadOnlyList<AiModel>> ListModelsAsync(CancellationToken cancellationToken = default);
}
