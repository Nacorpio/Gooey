# 05: Invalidation Causes for Signal writes

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** every Signal write is recorded as an Invalidation Cause when it happens (ADR-0011, ADR-0017), so the Inspector can later show which Signal made an Element update. Causes cannot be reconstructed afterwards, so they are recorded from the start.

- [x] Each write records which Signal changed and why in a preallocated ring buffer.
- [x] A test or tool can read the recorded causes in order.
- [x] Recording costs one branch per write when nothing reads the buffer, and allocates 0 bytes either way.
- [x] Recorded causes never contain the written value, following the privacy rule of ADR-0011.

## Comments

- API: `Gooey.InvalidationCauseLog.Start(capacity)` opens a preallocated ring buffer; `ToArray()` returns its causes oldest first; `TotalRecorded` counts every cause since it started; `Dispose()` stops recording and keeps the buffer readable. Every open log receives every cause, so parallel tests filter by `Signal<T>.Id`.
- `InvalidationCause` is a `readonly record struct (Sequence, Timestamp, SignalId, Reason)` with no reference fields, so it cannot hold the written value (ADR-0011); a test checks `RuntimeHelpers.IsReferenceOrContainsReferences<InvalidationCause>()` is false. `Sequence` is global across logs; `Timestamp` is `Stopwatch` ticks.
- `Signal<T>.Id` is a process-unique `long` from the internal `SignalIds.Next()`. The setter change is one line after `_value = value;`: `InvalidationCauseLog.RecordSignalWrite(Id);`. It is an inlined `if (_open.Length != 0)`; the recording path takes a `Lock` and is `NoInlining`.
- For later tickets: Signal Collections (04) add their own `InvalidationReason` members (insert, removal, move) and an internal `Record...` entry point next to `RecordSignalWrite`. Writes queued from other threads (03) should record when the write is applied on the UI thread, not when it is queued. M2 adds the Element to the cause when damage tracking exists; the Inspector can map `SignalId` to a name then.
