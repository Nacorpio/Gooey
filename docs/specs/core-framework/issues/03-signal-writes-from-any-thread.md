# 03: Signal writes from any thread apply at the next frame boundary

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** a background task, such as one streaming a model response, writes a Signal directly, and the write takes effect at the next frame boundary on the UI thread, never in the middle of one (ADR-0007, ADR-0017).

- [ ] A write from a thread other than the UI thread is queued instead of applied.
- [ ] Queued writes are applied in order when a frame boundary is drained; a test can trigger the drain without a window.
- [ ] Several writes to the same Signal before a drain notify subscribers once, with the last value.
- [ ] Queueing and draining allocate 0 bytes in steady state.
- [ ] Tests cover writes from several threads at once and check ordering per Signal.
