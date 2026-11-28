# 03: Signal writes from any thread apply at the next frame boundary

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** a background task, such as one streaming a model response, writes a Signal directly, and the write takes effect at the next frame boundary on the UI thread, never in the middle of one (ADR-0007, ADR-0017).

- [x] A write from a thread other than the UI thread is queued instead of applied.
- [x] Queued writes are applied in order when a frame boundary is drained; a test can trigger the drain without a window.
- [x] Several writes to the same Signal before a drain notify subscribers once, with the last value.
- [x] Queueing and draining allocate 0 bytes in steady state.
- [x] Tests cover writes from several threads at once and check ordering per Signal.

## Comments

- API: `Gooey.FrameQueue` in `src/Gooey/FrameQueue.cs`. `new FrameQueue()` binds the queue to the calling thread (its UI thread) and makes it `FrameQueue.Current` there; `Dispose` restores the previous one. `Drain()` applies the queued writes; it throws on another thread or when re-entered. Ticket 10's frame loop should create the queue on the UI thread before any Signal and call `Drain()` once per frame boundary; tests call it directly.
- A Signal captures `FrameQueue.Current` when constructed. A Signal created on a thread without a queue writes directly on every thread (the ticket 02 behavior), so existing tests are unaffected.
- The change to `Signal<T>` is one `if` at the top of the setter plus a separate block (`_frameQueue`, `_queuedValue`, `_isQueued`, `IQueuedWrite.Apply`, `Queue`). `Apply` goes back through the public setter on the UI thread, so the equality check, notifications and any later Invalidation Cause code run for queued writes too.
- Coalescing: a Signal keeps its place from its first write since the last drain and takes its last value; it notifies once. A write on the UI thread is applied at once; a value queued earlier in the same frame still lands at the drain, after it.
- Reading `Value` on a background thread returns the last drained value, so `signal.Value += x` there loses writes. The guide and XML example accumulate locally instead.
- Allocation test: the writer is one long-lived thread, warmed up before measuring; a fresh thread allocates about 800 B of per-thread setup.
