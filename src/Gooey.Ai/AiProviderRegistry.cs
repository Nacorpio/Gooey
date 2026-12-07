using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

namespace Gooey.Ai;

/// <summary>Holds the AI providers of an app and returns one by ID and capability.</summary>
/// <remarks>
/// <para>A capability is an interface that a provider implements, such as a chat or embedding interface. Asking for it here replaces casting, and says clearly whether the provider is missing or only lacks the capability.</para>
/// <para>The registry is safe to use from any thread.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var registry = new AiProviderRegistry();
/// registry.Register(new MyProvider());
///
/// if (registry.TryGet&lt;IMyCapability&gt;("my-provider", out var provider))
///     await provider.DoAsync();
/// </code>
/// </example>
public sealed class AiProviderRegistry
{
    /// <summary>The registered providers by ID, compared without regard to case.</summary>
    private readonly ConcurrentDictionary<string, IAiProvider> _providers = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Lists the providers that are registered, in no particular order.</summary>
    /// <returns>A new array of the providers, which does not change when more are registered.</returns>
    public IAiProvider[] GetProviders() => _providers.Values.ToArray();

    /// <summary>Adds a provider.</summary>
    /// <param name="provider">The provider, whose <see cref="IAiProvider.Id"/> is not empty or white space.</param>
    /// <exception cref="ArgumentNullException"><paramref name="provider"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The provider's ID is empty or white space, or a provider with that ID is already registered.</exception>
    public void Register(IAiProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentException.ThrowIfNullOrWhiteSpace(provider.Id, nameof(provider));

        if (!_providers.TryAdd(provider.Id, provider))
            throw new ArgumentException($"An AI provider with the ID '{provider.Id}' is already registered.", nameof(provider));
    }

    /// <summary>Gets a provider as a capability.</summary>
    /// <typeparam name="T">The capability, an interface the provider implements.</typeparam>
    /// <param name="id">The ID of the provider, compared without regard to case.</param>
    /// <returns>The provider.</returns>
    /// <exception cref="KeyNotFoundException">No provider with that ID is registered. The message lists the IDs that are.</exception>
    /// <exception cref="InvalidOperationException">The provider exists but does not implement <typeparamref name="T"/>.</exception>
    public T Get<T>(string id)
        where T : class, IAiProvider
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        if (!_providers.TryGetValue(id, out var provider))
            throw new KeyNotFoundException($"No AI provider with the ID '{id}' is registered. Registered providers: {Describe()}.");

        return provider as T
            ?? throw new InvalidOperationException($"The AI provider '{provider.Id}' does not support {typeof(T).Name}.");
    }

    /// <summary>Gets a provider as a capability, without throwing.</summary>
    /// <typeparam name="T">The capability, an interface the provider implements.</typeparam>
    /// <param name="id">The ID of the provider, compared without regard to case.</param>
    /// <param name="provider">The provider, or <see langword="null"/> when this returns <see langword="false"/>.</param>
    /// <returns><see langword="true"/> when a provider with that ID is registered and implements <typeparamref name="T"/>.</returns>
    public bool TryGet<T>(string id, [NotNullWhen(true)] out T? provider)
        where T : class, IAiProvider
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        provider = _providers.TryGetValue(id, out var found) ? found as T : null;
        return provider is not null;
    }

    /// <summary>Lists the registered IDs for an error message.</summary>
    /// <returns>The IDs, sorted and separated by commas, or <c>none</c>.</returns>
    private string Describe()
    {
        var ids = _providers.Values.Select(static provider => provider.Id).Order(StringComparer.OrdinalIgnoreCase).ToArray();
        return ids.Length == 0 ? "none" : string.Join(", ", ids);
    }
}
