namespace Gooey.Testing;

/// <summary>The exception thrown when a rendered frame does not match its golden image.</summary>
public sealed class GoldenImageMismatchException : Exception
{
    /// <summary>Creates an exception with no message.</summary>
    public GoldenImageMismatchException()
    {
    }

    /// <summary>Creates an exception that explains the mismatch.</summary>
    /// <param name="message">What differs, and where the actual image and the diff were written.</param>
    public GoldenImageMismatchException(string message)
        : base(message)
    {
    }

    /// <summary>Creates an exception that explains the mismatch and wraps its cause.</summary>
    /// <param name="message">What differs.</param>
    /// <param name="innerException">The failure that caused the mismatch.</param>
    public GoldenImageMismatchException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
