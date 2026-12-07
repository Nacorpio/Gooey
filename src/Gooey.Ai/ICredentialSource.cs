namespace Gooey.Ai;

/// <summary>Supplies the key for a provider, from an environment variable, a credential store or an app backend.</summary>
/// <remarks>
/// <para>A provider asks its source for the key on each request, so a source may rotate or refresh keys. Implementations never log a key or put it in an exception.</para>
/// </remarks>
public interface ICredentialSource
{
    /// <summary>Gets the key for a provider.</summary>
    /// <param name="providerId">The <see cref="IAiProvider.Id"/> of the provider.</param>
    /// <param name="cancellationToken">A token that cancels the request.</param>
    /// <returns>The key, or <see langword="null"/> when this source has none for the provider.</returns>
    public ValueTask<AiApiKey?> GetKeyAsync(string providerId, CancellationToken cancellationToken = default);
}
