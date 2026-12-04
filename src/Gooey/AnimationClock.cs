namespace Gooey;

/// <summary>The time source of a window's Animations and Wake-ups, which can be paused, slowed and stepped by hand.</summary>
/// <remarks>
/// <para>
/// Each window has one, <see cref="Window.AnimationClock"/>, which a Component reads from its Environment.
/// </para>
/// <para>
/// A <see cref="WakeUp"/> runs work at a time of the clock, for timed work such as a blinking caret, the frames of an
/// Animated Image or a Relative Time. The window stays in the On Demand Render Mode: its platform sleeps until the
/// earliest scheduled time, the due Wake-ups run at the start of a frame, after the queued Signal writes, and a frame is
/// presented only if one of them changes something.
/// </para>
/// <para>
/// A Wake-up created while a Component runs is disposed when the Component is unmounted, so create the Wake-ups of a
/// Component there and schedule them again whenever it needs to. A service that creates a Wake-up for itself must
/// therefore not do so for the first time while a Component runs.
/// </para>
/// <para>
/// A test pauses the clock and steps it, so timed behavior is the same on every run and nothing waits in real time.
/// What the clock reads comes from the <see cref="Platform.IPlatform.Time"/> of its window's platform.
/// </para>
/// <para>
/// The clock is used on the UI thread of its window.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// static Element Caret(ComponentSetup setup, Rect bounds)
/// {
///     var caret = setup.AddBox(bounds, Color.Black);
///     var clock = setup.Environment.Get&lt;AnimationClock&gt;();
///     clock.Schedule(TimeSpan.FromMilliseconds(530), caret, static (caret, wakeUp) =&gt;
///     {
///         caret.Fill = caret.Fill == Color.Black ? Color.White : Color.Black;
///         wakeUp.ScheduleAt(wakeUp.Due + TimeSpan.FromMilliseconds(530));
///     });
///
///     return caret;
/// }
///
/// // In a test:
/// headless.Window.AnimationClock.Pause();
/// headless.Window.AnimationClock.Step(TimeSpan.FromMilliseconds(530));
/// headless.RenderFrames();
/// </code>
/// </example>
public sealed class AnimationClock
{
    /// <summary>The longest the platform is asked to wait at once, after which the clock asks again for the rest.</summary>
    private static readonly TimeSpan _longestWait = TimeSpan.FromDays(1);

    /// <summary>The window the clock belongs to.</summary>
    private readonly Window _window;

    /// <summary>The time source.</summary>
    private readonly TimeProvider _time;

    /// <summary>The scheduled Wake-ups.</summary>
    private readonly WakeUpQueue _scheduled = new();

    /// <summary>The Wake-ups taken from the queue to run in the current frame.</summary>
    private WakeUp[] _ready = new WakeUp[8];

    /// <summary>The time of the clock at <see cref="_baseTimestamp"/>.</summary>
    private TimeSpan _baseTime;

    /// <summary>The timestamp of the time source from which a running clock has run on since <see cref="_baseTime"/>.</summary>
    private long _baseTimestamp;

    /// <summary>Whether due Wake-ups are running.</summary>
    private bool _isRunning;

    /// <summary>Whether the platform was last asked for a delayed frame, rather than to cancel it.</summary>
    private bool _isWaiting;

    /// <summary>Creates a running clock of a window that reads zero.</summary>
    /// <param name="window">The window.</param>
    /// <param name="time">The time source.</param>
    internal AnimationClock(Window window, TimeProvider time)
    {
        _window = window;
        _time = time;
        _baseTimestamp = time.GetTimestamp();
    }

    /// <summary>Gets the time of the clock, which starts at zero when its window opens and never goes back.</summary>
    /// <remarks>Read it on the UI thread.</remarks>
    public TimeSpan Now => IsPaused ? _baseTime : TimeAt(_time.GetTimestamp());

    /// <summary>Gets whether the clock stands still until it is resumed. The default is <see langword="false"/>.</summary>
    public bool IsPaused { get; private set; }

    /// <summary>Gets or sets how fast the clock runs against its time source, where <c>0.5</c> is half speed. The default is <c>1</c>.</summary>
    /// <remarks>It does not scale <see cref="Step"/>, and a paused clock stands still at every rate.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">The property is set to a value that is not a positive, finite number. Use <see cref="Pause"/> to stop the clock.</exception>
    /// <exception cref="InvalidOperationException">The property is set from a thread other than the UI thread.</exception>
    public double Rate
    {
        get;
        set
        {
            if (!(value > 0d) || double.IsPositiveInfinity(value))
                throw new ArgumentOutOfRangeException(nameof(value), value, "The rate of a clock must be a positive number.");

            _window.VerifyUiThread();
            if (field == value)
                return;

            if (!IsPaused)
                Rebase();

            field = value;
            Wait();
        }
    } = 1d;

    /// <summary>Stops the clock at its current time. Pausing a paused clock does nothing.</summary>
    /// <remarks>Wake-ups that are already due still run at the next frame.</remarks>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    public void Pause()
    {
        _window.VerifyUiThread();
        if (IsPaused)
            return;

        Rebase();
        IsPaused = true;
        Wait();
    }

    /// <summary>Lets a paused clock run on from its current time. Resuming a running clock does nothing.</summary>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    public void Resume()
    {
        _window.VerifyUiThread();
        if (!IsPaused)
            return;

        _baseTimestamp = _time.GetTimestamp();
        IsPaused = false;
        Wait();
    }

    /// <summary>Moves a paused clock forwards, and asks for a frame if a Wake-up is then due.</summary>
    /// <param name="duration">How far.</param>
    /// <remarks>The due Wake-ups run at the next frame, not during the call.</remarks>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="duration"/> is negative.</exception>
    /// <exception cref="InvalidOperationException">The clock is not paused, or the method is called from a thread other than the UI thread.</exception>
    public void Step(TimeSpan duration)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(duration, TimeSpan.Zero);

        _window.VerifyUiThread();
        if (!IsPaused)
            throw new InvalidOperationException("Only a paused Animation Clock can be stepped.");

        _baseTime += duration;
        Wait();
    }

    /// <summary>Creates a Wake-up that is not scheduled yet. One created while a Component runs is disposed when the Component is unmounted.</summary>
    /// <typeparam name="TState">The type of the state.</typeparam>
    /// <param name="state">What <paramref name="run"/> receives.</param>
    /// <param name="run">The work, which receives the state and the Wake-up.</param>
    /// <returns>The Wake-up.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="run"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    public WakeUp CreateWakeUp<TState>(TState state, Action<TState, WakeUp> run)
    {
        ArgumentNullException.ThrowIfNull(run);

        _window.VerifyUiThread();

        var wakeUp = new WakeUp<TState>(this, state, run);
        ComponentSetup.Current?.Own(wakeUp, wakeUp);

        return wakeUp;
    }

    /// <summary>Creates a Wake-up as <see cref="CreateWakeUp{TState}"/> does, and schedules it a time from now.</summary>
    /// <typeparam name="TState">The type of the state.</typeparam>
    /// <param name="delay">The time from now.</param>
    /// <param name="state">What <paramref name="run"/> receives.</param>
    /// <param name="run">The work, which receives the state and the Wake-up.</param>
    /// <returns>The Wake-up.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="run"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="delay"/> is negative.</exception>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    public WakeUp Schedule<TState>(TimeSpan delay, TState state, Action<TState, WakeUp> run)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(delay, TimeSpan.Zero);

        var wakeUp = CreateWakeUp(state, run);
        wakeUp.Schedule(delay);

        return wakeUp;
    }

    /// <summary>Schedules a Wake-up for a time, unless it is disposed.</summary>
    /// <param name="wakeUp">The Wake-up.</param>
    /// <param name="due">The time.</param>
    internal void Schedule(WakeUp wakeUp, TimeSpan due)
    {
        _window.VerifyUiThread();
        if (wakeUp.IsDisposed)
            return;

        Unschedule(wakeUp);
        wakeUp.Due = due;
        _scheduled.Add(wakeUp);
        Wait();
    }

    /// <summary>Takes back the scheduled run of a Wake-up, if there is one.</summary>
    /// <param name="wakeUp">The Wake-up.</param>
    internal void Cancel(WakeUp wakeUp)
    {
        _window.VerifyUiThread();
        if (!wakeUp.IsScheduled)
            return;

        Unschedule(wakeUp);
        Wait();
    }

    /// <summary>Runs the Wake-ups whose time has come, until one closes the window, then asks the platform to wait for the next one.</summary>
    /// <param name="failures">Collects the exceptions the work throws.</param>
    internal void RunDueWakeUps(ref List<Exception>? failures)
    {
        // Work that handles messages, such as one that opens a modal dialog, can reach the next frame before it returns.
        if (_isRunning)
            return;

        _isRunning = true;

        // All of them are taken first, so one that is scheduled again for a time that has passed waits for the next frame.
        var count = TakeDue();
        for (var i = 0; i < count; i++)
        {
            var wakeUp = _ready[i];
            _ready[i] = null!;
            if (!wakeUp.IsReady)
                continue;

            wakeUp.IsReady = false;
            if (_window.IsClosed)
                continue;

            // One failure must not keep the others from running, or the clock from waiting for the next.
            try
            {
                wakeUp.Run();
            }
            catch (Exception exception)
            {
                (failures ??= []).Add(exception);
            }
        }

        _isRunning = false;
        Wait();
    }

    /// <summary>Gets the time a running clock reads at a timestamp of its time source.</summary>
    /// <param name="timestamp">The timestamp.</param>
    /// <returns>The time.</returns>
    private TimeSpan TimeAt(long timestamp) => _baseTime + _time.GetElapsedTime(_baseTimestamp, timestamp) * Rate;

    /// <summary>Counts the time of a running clock afresh from the current moment.</summary>
    private void Rebase()
    {
        var timestamp = _time.GetTimestamp();
        _baseTime = TimeAt(timestamp);
        _baseTimestamp = timestamp;
    }

    /// <summary>Gets how long the time source takes to move the clock forwards, rounded up and no longer than <see cref="_longestWait"/>.</summary>
    /// <param name="duration">How far the clock is to move.</param>
    /// <returns>The time to wait.</returns>
    private TimeSpan RealTime(TimeSpan duration)
    {
        var ticks = Math.Ceiling(duration.Ticks / Rate);

        return ticks < _longestWait.Ticks ? TimeSpan.FromTicks((long)ticks) : _longestWait;
    }

    /// <summary>Moves the Wake-ups whose time has come from the queue to <see cref="_ready"/>, in the order they run.</summary>
    /// <returns>The number of them.</returns>
    private int TakeDue()
    {
        if (_scheduled.Count == 0)
            return 0;

        var now = Now;
        var count = 0;
        while (_scheduled.First is { } first && first.Due <= now)
        {
            if (count == _ready.Length)
                Array.Resize(ref _ready, _ready.Length * 2);

            _scheduled.Remove(first);
            first.IsReady = true;
            _ready[count++] = first;
        }

        return count;
    }

    /// <summary>Takes a Wake-up out of the queue and out of the current frame.</summary>
    /// <param name="wakeUp">The Wake-up.</param>
    private void Unschedule(WakeUp wakeUp)
    {
        if (wakeUp.Slot != WakeUp.NoSlot)
            _scheduled.Remove(wakeUp);

        wakeUp.IsReady = false;
    }

    /// <summary>Asks the platform for a frame when the earliest Wake-up is due, or to stop waiting when there is none to wait for.</summary>
    private void Wait()
    {
        // The frame that is running Wake-ups asks once, when they have all run.
        if (_isRunning)
            return;

        var delay = Timeout.InfiniteTimeSpan;
        if (_scheduled.First is { } first)
        {
            var remaining = first.Due - Now;
            if (remaining <= TimeSpan.Zero)
                delay = TimeSpan.Zero;
            else if (!IsPaused)
                delay = RealTime(remaining);
        }

        var waits = delay != Timeout.InfiniteTimeSpan;
        if (!waits && !_isWaiting)
            return;

        _isWaiting = waits;
        _window.RequestFrameAfter(delay);
    }
}
