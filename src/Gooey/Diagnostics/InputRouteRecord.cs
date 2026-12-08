using Gooey.Input;

namespace Gooey.Diagnostics;

/// <summary>What happened to one Input Event: its kind, its target, and how many Interceptors and Behaviors it reached.</summary>
/// <remarks>
/// <para>
/// Read the Interceptors and Behaviors the event reached with <see cref="InputRouteLog.CopySteps"/>.
/// </para>
/// </remarks>
/// <param name="Sequence">The number of the record, counting from <c>0</c> for the first event recorded since the log was created.</param>
/// <param name="Timestamp">The <see cref="System.Diagnostics.Stopwatch"/> timestamp at which the event was dispatched.</param>
/// <param name="Kind">The case of the Input Event.</param>
/// <param name="PointerKind">What the pointer did, when <paramref name="Kind"/> is <see cref="InputEventKind.Pointer"/>.</param>
/// <param name="Target">The Element the event was for.</param>
/// <param name="StepCount">The number of Interceptors and Behaviors the event reached and that the log kept.</param>
/// <param name="StepsDropped">The number of further Interceptors and Behaviors it reached that did not fit in <see cref="InputRouteLog.MaxStepsPerEvent"/>.</param>
/// <param name="IsHandled">Whether an Interceptor or a Behavior handled the event. The last step is then the one that did.</param>
/// <param name="FramesPresentedBefore">The number of frames the window had presented when the event was dispatched.</param>
public readonly record struct InputRouteRecord(
    long Sequence,
    long Timestamp,
    InputEventKind Kind,
    PointerEventKind PointerKind,
    ElementId Target,
    int StepCount,
    int StepsDropped,
    bool IsHandled,
    long FramesPresentedBefore)
{
    /// <summary>Gets the number of the first frame presented after the event was dispatched, which is the frame that shows what the event changed. Find it in the <see cref="FrameTimeline"/> by its <see cref="FrameRecord.FrameNumber"/>.</summary>
    public long FrameNumber => FramesPresentedBefore + 1;
}
