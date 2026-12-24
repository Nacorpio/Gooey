namespace Gooey.Ai;

/// <summary>An <see cref="IAiRedactionRule"/> that removes secrets an app knows by value, such as a password or an internal host name.</summary>
/// <remarks>Matching is exact and case-sensitive. When one secret contains another, the longer one is removed first.</remarks>
/// <example>
/// <code language="csharp">
/// var rule = new AiLiteralRedactionRule(["hunter2", "db.internal.example"]);
/// </code>
/// </example>
public sealed class AiLiteralRedactionRule : IAiRedactionRule
{
    /// <summary>The secrets, longest first.</summary>
    private readonly string[] _secrets;

    /// <summary>The text that replaces a secret.</summary>
    private readonly string _replacement;

    /// <summary>Creates a rule that removes <paramref name="secrets"/>.</summary>
    /// <param name="secrets">The secrets to remove. Empty ones are ignored.</param>
    /// <param name="replacement">The text that replaces each secret. The default is <c>[REDACTED]</c>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="secrets"/> or <paramref name="replacement"/> is <see langword="null"/>.</exception>
    public AiLiteralRedactionRule(IEnumerable<string> secrets, string replacement = "[REDACTED]")
    {
        ArgumentNullException.ThrowIfNull(secrets);
        ArgumentNullException.ThrowIfNull(replacement);

        _secrets = [.. secrets.Where(static secret => !string.IsNullOrEmpty(secret)).Distinct(StringComparer.Ordinal).OrderByDescending(static secret => secret.Length)];
        _replacement = replacement;
    }

    /// <inheritdoc/>
    public string Redact(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        foreach (var secret in _secrets)
            text = text.Replace(secret, _replacement, StringComparison.Ordinal);

        return text;
    }
}
