using System.Diagnostics;
using Gooey.Input;

namespace Gooey.Diagnostics;

/// <summary>The record of the routes of a window's recent Input Events: which Interceptors and Behaviors each event reached, and which handled it (ADR-0011).</summary>
/// <remarks>
/// <para>
/// A log records nothing until <see cref="Start"/> is called, and costs one comparison per event while it is off. It
/// keeps the last <see cref="Capacity"/> events, with up to <see cref="MaxStepsPerEvent"/> Interceptors and Behaviors
/// each, in buffers that <see cref="Start"/> allocates once, so recording allocates nothing. It may be read from any
/// thread.
/// </para>
/// <para>
/// Records name handlers by label, resolved when read: the <see cref="Behavior.Label"/> or the label passed to
/// <see cref="Element.Intercept{TInput}"/>, else the type name. The <see cref="InputRouteRecord.FrameNumber"/> of a
/// record says which frame of the <see cref="FrameTimeline"/> first showed what the event changed. An event whose
/// handler throws is not recorded.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// window.InputRoute.Start();
///
/// // ... the user clicks ...
///
/// Span&lt;InputRouteRecord&gt; events = stackalloc InputRouteRecord[8];
/// Span&lt;InputRouteStep&gt; steps = stackalloc InputRouteStep[InputRouteLog.MaxStepsPerEvent];
/// var count = window.InputRoute.CopyRecent(events);
/// var stepCount = window.InputRoute.CopySteps(events[count - 1], steps);
/// foreach (var step in steps[..stepCount])
///     Console.WriteLine($"{step.Phase} {step.Label}{(step.IsHandled ? " handled it" : "")}");
/// </code>
/// </example>
public sealed class InputRouteLog
{
    /// <summary>The number of events a log keeps unless told otherwise.</summary>
    public const int DefaultCapacity = 256;

    /// <summary>The most Interceptors and Behaviors a record keeps.</summary>
    public const int MaxStepsPerEvent = 32;

    /// <summary>The window.</summary>
    private readonly Window _window;

    /// <summary>Guards the buffers and the counters.</summary>
    private readonly Lock _gate = new();

    /// <summary>The number of events to keep.</summary>
    private readonly int _capacity;

    /// <summary>The ring buffer of events, or <see langword="null"/> before the first <see cref="Start"/>.</summary>
    private InputRouteRecord[]? _records;

    /// <summary>The ring buffer of steps, <see cref="MaxStepsPerEvent"/> for each event.</summary>
    private InputRouteStep[]? _steps;

    /// <summary>The number of events recorded.</summary>
    private long _recorded;

    /// <summary>The event that is being dispatched.</summary>
    private InputRouteRecord _pending;

    /// <summary>The number of steps of the event being dispatched, including those that did not fit.</summary>
    private int _pendingSteps;

    /// <summary>Whether the log is recording.</summary>
    private volatile bool _isRecording;

    /// <summary>Creates a log that is not recording.</summary>
    /// <param name="window">The window.</param>
    /// <param name="capacity">The number of recent events to keep.</param>
    internal InputRouteLog(Window window, int capacity = DefaultCapacity)
    {
        _window = window;
        _capacity = capacity;
    }

    /// <summary>Gets the number of recent events the log keeps.</summary>
    public int Capacity => _capacity;

    /// <summary>Gets whether the log is recording. The default is <see langword="false"/>.</summary>
    public bool IsRecording => _isRecording;

    /// <summary>Gets the number of events recorded since the log was created, including those that were overwritten.</summary>
    public long EventsRecorded
    {
        get
        {
            lock (_gate)
                return _recorded;
        }
    }

    /// <summary>Starts recording the route of each Input Event, and allocates the buffers on the first call.</summary>
    /// <remarks>Calling it while recording does nothing.</remarks>
    public void Start()
    {
        lock (_gate)
        {
            _records ??= new InputRouteRecord[_capacity];
            _steps ??= new InputRouteStep[_capacity * MaxStepsPerEvent];
            _isRecording = true;
        }

        _window.SetRecordingRoute(this);
    }

    /// <summary>Stops recording. The records stay readable.</summary>
    public void Stop()
    {
        _isRecording = false;
        _window.SetRecordingRoute(null);
    }

    /// <summary>Copies the most recent events, oldest first.</summary>
    /// <param name="destination">The span to copy into; at most its length of events is copied.</param>
    /// <returns>The number of events copied.</returns>
    public int CopyRecent(Span<InputRouteRecord> destination)
    {
        lock (_gate)
        {
            if (_records is not { } records)
                return 0;

            var count = (int)Math.Min(Math.Min(_recorded, records.Length), destination.Length);
            var first = _recorded - count;

            for (var i = 0; i < count; i++)
                destination[i] = records[(int)((first + i) % records.Length)];

            return count;
        }
    }

    /// <summary>Copies the Interceptors and Behaviors an event reached, in the order they ran.</summary>
    /// <param name="record">The event, from <see cref="CopyRecent"/>.</param>
    /// <param name="destination">The span to copy into; at most its length of steps is copied.</param>
    /// <returns>The number of steps copied, which is <c>0</c> when the log has recorded over the event.</returns>
    public int CopySteps(in InputRouteRecord record, Span<InputRouteStep> destination)
    {
        lock (_gate)
        {
            if (_steps is null || record.Sequence < _recorded - _capacity || record.Sequence >= _recorded)
                return 0;

            var count = Math.Min(record.StepCount, destination.Length);
            var start = (int)(record.Sequence % _capacity) * MaxStepsPerEvent;

            _steps.AsSpan(start, count).CopyTo(destination);

            return count;
        }
    }

    /// <summary>Starts the record of an event that is being dispatched.</summary>
    /// <param name="input">The Input Event.</param>
    /// <param name="target">The Element the event is for.</param>
    internal void Begin(in InputEvent input, ElementId target)
    {
        var pointerKind = input.TryGetValue(out PointerInput pointer) ? pointer.Kind : default;
        var frames = _window.Timeline.FramesPresented;

        lock (_gate)
        {
            _pending = new InputRouteRecord(_recorded, Stopwatch.GetTimestamp(), input.Kind, pointerKind, target, 0, 0, false, frames);
            _pendingSteps = 0;
        }
    }

    /// <summary>Records that the event reached an Interceptor or a Behavior, before it runs.</summary>
    /// <param name="element">The Element the handler is attached to.</param>
    /// <param name="phase">Where the event is on its route.</param>
    /// <param name="handler">The Interceptor or the Behavior.</param>
    internal void Reached(ElementId element, InputPhase phase, object handler)
    {
        lock (_gate)
        {
            if (_steps is not { } steps)
                return;

            if (_pendingSteps < MaxStepsPerEvent)
                steps[(int)(_recorded % _capacity) * MaxStepsPerEvent + _pendingSteps] = new InputRouteStep(element, phase, handler, false);

            _pendingSteps++;
        }
    }

    /// <summary>Finishes the record of the event.</summary>
    /// <param name="isHandled">Whether a handler handled the event.</param>
    internal void End(bool isHandled)
    {
        lock (_gate)
        {
            if (_records is not { } records || _steps is not { } steps)
                return;

            var kept = Math.Min(_pendingSteps, MaxStepsPerEvent);
            var start = (int)(_recorded % _capacity) * MaxStepsPerEvent;

            // The handler is the last step reached, because the route ends there. A step that did not fit cannot be marked.
            if (isHandled && _pendingSteps == kept && kept > 0)
                steps[start + kept - 1] = steps[start + kept - 1].AsHandled();

            records[(int)(_recorded % _capacity)] = _pending with { StepCount = kept, StepsDropped = _pendingSteps - kept, IsHandled = isHandled };
            _recorded++;
        }
    }
}
