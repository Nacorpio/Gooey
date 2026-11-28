namespace Gooey;

/// <summary>Hands out the identifiers of Signals.</summary>
internal static class SignalIds
{
    /// <summary>The last identifier handed out.</summary>
    private static long _last;

    /// <summary>Returns a new identifier, unique in the process.</summary>
    /// <returns>The identifier, starting at 1.</returns>
    public static long Next() => Interlocked.Increment(ref _last);
}
