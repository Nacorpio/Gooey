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

- API: `Gooey.InvalidationCauseLog.Start(capacity)` opens a preallocated ring buffer; `ToArray()` returns its causes oldest first; `TotalRecorded` counts every cause since it started; `Dispose()` stops recording and keeps the buffer readable. A log records only the writes applied on the thread that started it (each log stores `Environment.CurrentManagedThreadId` at `Start`; recording skips logs of other threads; a `[ThreadStatic]` list was rejected because its first touch allocates 32 B on each writing thread). Writes queued from other threads (ticket 03) are applied on the UI thread at the drain, so a log started on the UI thread sees them then; writes other threads apply directly to Signals without a Frame Queue stay out of it. This replaced an earlier process-wide design in which parallel tests overflowed each other's buffers. Tests still filter by `Signal<T>.Id`, because another test can run on the same thread while one awaits. `ToArray`, `TotalRecorded` and `Dispose` work from any thread (a per-log lock).
- Hot path: `RecordSignalWrite` is an inlined `if (_open.Length != 0)` on the process-wide array of open logs, so a write pays one branch while no log is open anywhere; the `NoInlining` recording path then compares each open log's thread ID with the caller's.
- `InvalidationCause` is a `readonly record struct (Sequence, Timestamp, SignalId, Reason)` with no reference fields, so it cannot hold the written value (ADR-0011); a test checks `RuntimeHelpers.IsReferenceOrContainsReferences<InvalidationCause>()` is false. `Sequence` is global across logs; `Timestamp` is `Stopwatch` ticks.
- `Signal<T>.Id` is a process-unique `long` from the internal `SignalIds.Next()`. The setter change is one line after `_value = value;`: `InvalidationCauseLog.RecordSignalWrite(Id);`.
- For later tickets: Signal Collections (04) add their own `InvalidationReason` members (insert, removal, move) and an internal `Record...` entry point next to `RecordSignalWrite`. Writes queued from other threads (03) should record when the write is applied on the UI thread, not when it is queued. M2 adds the Element to the cause when damage tracking exists; the Inspector can map `SignalId` to a name then.
