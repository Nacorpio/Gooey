using System.Runtime.ExceptionServices;

namespace Gooey;

/// <content>The Animation Clock of the window.</content>
public sealed partial class Window
{
    /// <summary>Whether the Wake-ups of the frame that is starting are running.</summary>
    private bool _isWaking;

    /// <summary>Gets the Animation Clock of the window, which Components also read from the Environment.</summary>
    /// <remarks>
    /// <para>
    /// The window stays in the On Demand Render Mode while Wake-ups are scheduled: it presents nothing until one of them
    /// changes something.
    /// </para>
    /// </remarks>
    public AnimationClock AnimationClock { get; }

    /// <summary>Applies what happened since the last frame: first the queued Signal writes, then the Wake-ups that are due.</summary>
    /// <exception cref="Exception">A queued write or a Wake-up threw. Every other one was still applied.</exception>
    /// <exception cref="AggregateException">Both a queued write and a Wake-up threw, or more than one Wake-up did.</exception>
    private void Update()
    {
        List<Exception>? failures = null;
        try
        {
            FrameQueue.Drain();
        }
        catch (Exception exception)
        {
            failures = [exception];
        }

        // The frame that is starting presents what Wake-ups change, so those changes ask the platform for no other.
        _isWaking = true;
        AnimationClock.RunDueWakeUps(ref failures);
        _isWaking = false;

        if (failures is null)
            return;

        if (failures.Count == 1)
            ExceptionDispatchInfo.Throw(failures[0]);

        throw new AggregateException("More than one write or Wake-up failed.", failures);
    }

    /// <summary>Asks the platform for a frame once a time has passed, or to stop waiting for one.</summary>
    /// <param name="delay">The time, or <see cref="Timeout.InfiniteTimeSpan"/> to stop waiting.</param>
    internal void RequestFrameAfter(TimeSpan delay)
    {
        // A closed window has no operating system window left to wait with.
        if (!IsClosed)
            _platformWindow.RequestFrameAfter(delay);
    }
}
