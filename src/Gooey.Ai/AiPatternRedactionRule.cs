using System.Text.RegularExpressions;

namespace Gooey.Ai;

/// <summary>An <see cref="IAiRedactionRule"/> that removes every match of a regular expression, with built-in rules for API keys and email addresses.</summary>
/// <example>
/// <code language="csharp">
/// IAiRedactionRule[] rules = [AiPatternRedactionRule.ApiKeys, AiPatternRedactionRule.EmailAddresses];
/// </code>
/// </example>
public sealed partial class AiPatternRedactionRule : IAiRedactionRule
{
    /// <summary>The time a match may take, which stops a pattern that backtracks without end.</summary>
    private const int MatchTimeoutMilliseconds = 250;

    /// <summary>The pattern.</summary>
    private readonly Regex _pattern;

    /// <summary>The text that replaces a match.</summary>
    private readonly string _replacement;

    /// <summary>Creates a rule that replaces every match of <paramref name="pattern"/>.</summary>
    /// <param name="pattern">The pattern to remove.</param>
    /// <param name="replacement">The text that replaces each match, taken literally.</param>
    /// <exception cref="ArgumentNullException"><paramref name="pattern"/> or <paramref name="replacement"/> is <see langword="null"/>.</exception>
    public AiPatternRedactionRule(Regex pattern, string replacement)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        ArgumentNullException.ThrowIfNull(replacement);

        _pattern = pattern;
        _replacement = replacement.Replace("$", "$$", StringComparison.Ordinal);
    }

    /// <summary>Gets a rule that removes common API keys and tokens: <c>sk-</c> keys (including OpenRouter and Anthropic), AWS access key IDs, GitHub and Slack tokens, Google API keys and Bearer tokens.</summary>
    public static AiPatternRedactionRule ApiKeys { get; } = new(ApiKeyPattern(), "[API KEY]");

    /// <summary>Gets a rule that removes email addresses.</summary>
    public static AiPatternRedactionRule EmailAddresses { get; } = new(EmailPattern(), "[EMAIL]");

    /// <inheritdoc/>
    public string Redact(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return _pattern.Replace(text, _replacement);
    }

    /// <summary>Gets the pattern of common API keys.</summary>
    [GeneratedRegex(@"\bsk-[A-Za-z0-9_\-]{16,}|\bAKIA[0-9A-Z]{16}\b|\bgh[pousr]_[A-Za-z0-9]{30,}|\bxox[abprs]-[A-Za-z0-9\-]{10,}|\bAIza[0-9A-Za-z_\-]{35}\b|\bBearer\s+[A-Za-z0-9._~+/=\-]{20,}", RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
    private static partial Regex ApiKeyPattern();

    /// <summary>Gets the pattern of email addresses.</summary>
    [GeneratedRegex(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9\-]+(?:\.[A-Za-z0-9\-]+)*\.[A-Za-z]{2,}", RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
    private static partial Regex EmailPattern();
}
