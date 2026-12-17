/// <summary>Runs the code of a test that counts allocated bytes for long enough that the runtime has finished compiling it.</summary>
/// <remarks>
/// <para>
/// The runtime compiles a hot method again in a faster tier after a delay, and allocates a little on the calling thread while it
/// switches over. A fixed number of warm-up rounds ends before that, and the switch then lands inside the measured loop one run
/// in several. Warming up for a length of time ends after it.
/// </para>
/// </remarks>
public static class AllocationWarmUp
{
    /// <summary>The time the warm-up runs, in milliseconds.</summary>
    private const int Milliseconds = 500;

    /// <summary>Runs a step again and again until the warm-up time has passed.</summary>
    /// <param name="step">The code the test measures afterwards, given the number of the round, from <c>0</c>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="step"/> is <see langword="null"/>.</exception>
    public static void Run(Action<int> step)
    {
        ArgumentNullException.ThrowIfNull(step);

        var clock = System.Diagnostics.Stopwatch.StartNew();
        for (var round = 0; clock.ElapsedMilliseconds < Milliseconds; round++)
            step(round);
    }
}
