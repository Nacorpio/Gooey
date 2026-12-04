namespace Gooey.Testing;

/// <summary>A time source that moves only when a test advances it, so timed behavior is the same on every run.</summary>
/// <remarks>
/// <para>
/// Pass it to a <see cref="HeadlessWindow"/> or a <see cref="HeadlessPlatform"/> to decide what time its Animation
/// Clock reads. To only stop and step the clock of one window, <see cref="AnimationClock.Pause"/> and
/// <see cref="AnimationClock.Step"/> are enough.
/// </para>
/// <para>
/// Timers are not supported, because nothing would fire them.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var time = new ManualTimeProvider();
/// using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(320, 200), time: time);
///
/// time.Advance(TimeSpan.FromMilliseconds(500));
/// headless.RenderFrames(); // Runs the wake-ups that are due by now.
/// </code>
/// </example>
public sealed class ManualTimeProvider : TimeProvider
{
    /// <summary>The time advanced so far, in ticks.</summary>
    private long _ticks;

    /// <inheritdoc/>
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    /// <inheritdoc/>
    public override long GetTimestamp() => Interlocked.Read(ref _ticks);

    /// <summary>Gets the date and time reached, which starts at <see cref="DateTimeOffset.UnixEpoch"/>.</summary>
    /// <returns>The date and time, in UTC.</returns>
    public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddTicks(GetTimestamp());

    /// <summary>Throws, because a manual time source has no timers.</summary>
    /// <param name="callback">The work of the timer.</param>
    /// <param name="state">What the work receives.</param>
    /// <param name="dueTime">The time until the first run.</param>
    /// <param name="period">The time between runs.</param>
    /// <returns>Nothing.</returns>
    /// <exception cref="NotSupportedException">Always.</exception>
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
        throw new NotSupportedException($"A {nameof(ManualTimeProvider)} has no timers.");

    /// <summary>Moves the time forwards.</summary>
    /// <param name="duration">How far.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="duration"/> is negative.</exception>
    public void Advance(TimeSpan duration)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(duration, TimeSpan.Zero);

        Interlocked.Add(ref _ticks, duration.Ticks);
    }
}
