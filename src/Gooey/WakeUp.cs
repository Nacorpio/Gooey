namespace Gooey;

/// <summary>A request to an <see cref="AnimationClock"/> to run work on the UI thread at a time of the clock.</summary>
/// <remarks>
/// <para>
/// A Wake-up runs once each time it is scheduled, at the start of the first frame at which its time has come, and never
/// before. Make one with <see cref="AnimationClock.CreateWakeUp{TState}"/> and keep it: scheduling it again, such as
/// from its own work to repeat it, allocates nothing.
/// </para>
/// <para>
/// A Wake-up is used on the UI thread of its window.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var blink = clock.CreateWakeUp(caret, static (caret, wakeUp) =&gt;
/// {
///     caret.Toggle();
///     wakeUp.ScheduleAt(wakeUp.Due + TimeSpan.FromMilliseconds(530));
/// });
/// blink.Schedule(TimeSpan.FromMilliseconds(530));
/// </code>
/// </example>
public abstract class WakeUp : IDisposable
{
    /// <summary>The <see cref="Slot"/> of a Wake-up that is not in the queue.</summary>
    internal const int NoSlot = -1;

    /// <summary>The clock that runs the Wake-up.</summary>
    private readonly AnimationClock _clock;

    /// <summary>Creates a Wake-up of a clock that is not scheduled.</summary>
    /// <param name="clock">The clock.</param>
    private protected WakeUp(AnimationClock clock) => _clock = clock;

    /// <summary>Gets whether the Wake-up waits to run.</summary>
    public bool IsScheduled => Slot != NoSlot || IsReady;

    /// <summary>Gets the time of the clock the Wake-up was last scheduled for. The default is <see cref="TimeSpan.Zero"/>.</summary>
    /// <remarks>It still holds that time while the work runs, so work that repeats can schedule the next run from it and not drift.</remarks>
    public TimeSpan Due { get; internal set; }

    /// <summary>Gets or sets the place of the Wake-up in the queue of scheduled ones.</summary>
    internal int Slot { get; set; } = NoSlot;

    /// <summary>Gets or sets the number that orders Wake-ups due at the same time.</summary>
    internal long Order { get; set; }

    /// <summary>Gets or sets whether the Wake-up was taken from the queue to run in the current frame.</summary>
    internal bool IsReady { get; set; }

    /// <summary>Gets whether the Wake-up was disposed.</summary>
    internal bool IsDisposed { get; private set; }

    /// <summary>Schedules the Wake-up a time from now, in place of the time it was scheduled for.</summary>
    /// <param name="delay">The time from now. With <see cref="TimeSpan.Zero"/> it runs at the next frame, which is asked for at once.</param>
    /// <remarks>Scheduling a disposed Wake-up does nothing.</remarks>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="delay"/> is negative.</exception>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    public void Schedule(TimeSpan delay)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(delay, TimeSpan.Zero);

        _clock.Schedule(this, _clock.Now + delay);
    }

    /// <summary>Schedules the Wake-up for a time of the clock, in place of the time it was scheduled for.</summary>
    /// <param name="time">The time, as <see cref="AnimationClock.Now"/> counts it. A time that has passed runs at the next frame.</param>
    /// <remarks>
    /// <para>
    /// A Wake-up runs at most once a frame. Work that repeats by scheduling itself from <see cref="Due"/> and has fallen
    /// behind catches up one run a frame. Scheduling a disposed Wake-up does nothing.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    public void ScheduleAt(TimeSpan time) => _clock.Schedule(this, time);

    /// <summary>Takes back the scheduled run, if there is one. The Wake-up can be scheduled again.</summary>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    public void Cancel() => _clock.Cancel(this);

    /// <summary>Cancels the Wake-up for good and lets go of its work and state. Disposing it again does nothing.</summary>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    public void Dispose()
    {
        if (IsDisposed)
            return;

        _clock.Cancel(this);
        IsDisposed = true;
        Release();
    }

    /// <summary>Runs the work.</summary>
    internal abstract void Run();

    /// <summary>Lets go of the work and the state.</summary>
    private protected abstract void Release();
}

/// <summary>A Wake-up whose work receives a state.</summary>
/// <typeparam name="TState">The type of the state.</typeparam>
/// <param name="clock">The clock.</param>
/// <param name="state">What <paramref name="run"/> receives.</param>
/// <param name="run">The work.</param>
internal sealed class WakeUp<TState>(AnimationClock clock, TState state, Action<TState, WakeUp> run) : WakeUp(clock)
{
    /// <summary>What the work receives.</summary>
    private TState _state = state;

    /// <summary>The work, or <see langword="null"/> once the Wake-up is disposed.</summary>
    private Action<TState, WakeUp>? _run = run;

    /// <inheritdoc/>
    internal override void Run() => _run?.Invoke(_state, this);

    /// <inheritdoc/>
    private protected override void Release()
    {
        _run = null;
        _state = default!;
    }
}
