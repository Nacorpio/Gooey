namespace Gooey.Markdown;

/// <summary>A link reference definition, such as <c>[label]: /url "title"</c>.</summary>
/// <param name="Destination">The destination as written, without the enclosing angle brackets. Backslash escapes and entities are not resolved yet.</param>
/// <param name="Title">The title as written, without its quotes, or <see langword="null"/> when the definition has none.</param>
public readonly record struct MarkdownLinkDefinition(string Destination, string? Title);
