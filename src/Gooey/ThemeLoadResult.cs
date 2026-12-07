namespace Gooey;

/// <summary>The outcome of loading a Theme from JSON.</summary>
/// <param name="Theme">The loaded Theme when <paramref name="IsValid"/>, else the Theme it falls back to.</param>
/// <param name="IsValid"><see langword="true"/> when the document had no problem.</param>
/// <param name="Messages">What is wrong, one message for each problem, each naming the Token. Empty when <paramref name="IsValid"/>.</param>
/// <param name="Name">The name the document gives the Theme, or <see langword="null"/>.</param>
public sealed record ThemeLoadResult(Theme Theme, bool IsValid, IReadOnlyList<string> Messages, string? Name);
