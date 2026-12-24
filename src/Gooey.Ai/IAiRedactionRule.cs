namespace Gooey.Ai;

/// <summary>A Strategy that removes one kind of secret or personal data from text before it is sent to an AI Provider.</summary>
/// <example>
/// <code language="csharp">
/// public sealed class PhoneRule : IAiRedactionRule
/// {
///     public string Redact(string text) => Regex.Replace(text, @"\+\d{8,}", "[PHONE]");
/// }
/// </code>
/// </example>
public interface IAiRedactionRule
{
    /// <summary>Removes what the rule is for from <paramref name="text"/>.</summary>
    /// <param name="text">The text to clean.</param>
    /// <returns>The text with each match replaced by a placeholder, or <paramref name="text"/> itself when nothing matched.</returns>
    public string Redact(string text);
}
