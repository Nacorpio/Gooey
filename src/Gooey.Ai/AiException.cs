namespace Gooey.Ai;

/// <summary>The exception a provider throws when a call fails, which carries the normalized <see cref="AiError"/>.</summary>
public sealed class AiException : Exception
{
    /// <summary>Creates an exception for <paramref name="error"/>.</summary>
    /// <param name="error">What went wrong.</param>
    /// <param name="innerException">The exception that caused the failure, or <see langword="null"/> when there is none.</param>
    /// <exception cref="ArgumentNullException"><paramref name="error"/> is <see langword="null"/>.</exception>
    public AiException(AiError error, Exception? innerException = null)
        : base(error?.Message, innerException)
    {
        ArgumentNullException.ThrowIfNull(error);

        Error = error;
    }

    /// <summary>Gets what went wrong.</summary>
    public AiError Error { get; }
}
