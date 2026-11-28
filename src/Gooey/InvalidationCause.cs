namespace Gooey;

/// <summary>A record of something that made part of the UI need layout or drawing again.</summary>
/// <param name="Sequence">The position of the cause among all recorded causes, starting at 1. Later causes have larger numbers.</param>
/// <param name="Timestamp">The time the cause happened, in <see cref="System.Diagnostics.Stopwatch"/> ticks.</param>
/// <param name="SignalId">The <see cref="Signal{T}.Id"/> of the Signal that changed.</param>
/// <param name="Reason">Why the Signal changed.</param>
/// <remarks>
/// <para>A cause never holds the written value or any other object, so recorded causes cannot leak message text or field values (ADR-0011).</para>
/// </remarks>
public readonly record struct InvalidationCause(long Sequence, long Timestamp, long SignalId, InvalidationReason Reason);
