namespace Gooey.Ai;

/// <summary>Reads provider keys from environment variables, which suits development and nothing else.</summary>
/// <remarks>
/// <para>Each provider ID is mapped to the name of one variable. A provider with no mapping, or whose variable is unset or empty, has no key.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var source = new EnvironmentCredentialSource(new Dictionary&lt;string, string&gt; { ["openrouter"] = "OPENROUTER_API_KEY" });
/// var key = await source.GetKeyAsync("openrouter");
/// </code>
/// </example>
public sealed class EnvironmentCredentialSource : ICredentialSource
{
    /// <summary>The variable name of each provider ID.</summary>
    private readonly Dictionary<string, string> _variables;

    /// <summary>Creates a source that reads the variables named in <paramref name="variables"/>.</summary>
    /// <param name="variables">The name of the environment variable for each provider ID. IDs are compared without regard to case.</param>
    /// <exception cref="ArgumentNullException"><paramref name="variables"/> is <see langword="null"/>.</exception>
    public EnvironmentCredentialSource(IReadOnlyDictionary<string, string> variables)
    {
        ArgumentNullException.ThrowIfNull(variables);

        _variables = new(variables, StringComparer.OrdinalIgnoreCase);
    }

    /// <inheritdoc/>
    public ValueTask<AiApiKey?> GetKeyAsync(string providerId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerId);

        if (!_variables.TryGetValue(providerId, out var name))
            return ValueTask.FromResult<AiApiKey?>(null);

        var value = Environment.GetEnvironmentVariable(name);
        return ValueTask.FromResult<AiApiKey?>(string.IsNullOrEmpty(value) ? null : new AiApiKey(value));
    }
}
