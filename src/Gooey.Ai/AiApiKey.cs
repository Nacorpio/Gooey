using System.Diagnostics;

namespace Gooey.Ai;

/// <summary>A secret key for a provider, which never appears in logs, exceptions or text output.</summary>
/// <remarks>
/// <para>The only way to read the key is <see cref="Reveal"/>, so a provider's code that sends it is easy to find. <see cref="ToString"/> never returns the key, and the type is a class so it has no member-wise text output.</para>
/// </remarks>
[DebuggerDisplay("AiApiKey(hidden)")]
public sealed class AiApiKey
{
    /// <summary>The secret.</summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly string _value;

    /// <summary>Creates a key that holds <paramref name="value"/>.</summary>
    /// <param name="value">The secret, which is not empty or white space.</param>
    /// <exception cref="ArgumentException"><paramref name="value"/> is empty or white space.</exception>
    public AiApiKey(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        _value = value;
    }

    /// <summary>Gets the secret, to put it in a request.</summary>
    /// <returns>The secret.</returns>
    public string Reveal() => _value;

    /// <summary>Gets a fixed text that hides the secret.</summary>
    /// <returns>The text <c>AiApiKey(hidden)</c>.</returns>
    public override string ToString() => "AiApiKey(hidden)";
}
