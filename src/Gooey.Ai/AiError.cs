namespace Gooey.Ai;

/// <summary>A failure of a provider call, with a normalized kind so apps handle every provider the same way.</summary>
/// <param name="Kind">The normalized reason.</param>
/// <param name="Message">What went wrong, for logs and for users. It never contains a key.</param>
/// <param name="ProviderCode">The provider's own error code, or <see langword="null"/> when it gave none.</param>
/// <param name="RetryAfter">How long to wait before trying again, or <see langword="null"/> when the provider did not say.</param>
public sealed record AiError(
    AiErrorKind Kind,
    string Message,
    string? ProviderCode = null,
    TimeSpan? RetryAfter = null);
