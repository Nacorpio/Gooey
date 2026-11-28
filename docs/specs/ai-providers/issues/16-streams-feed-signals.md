# 16: Streams feed Signals

Status: ready-for-agent
Type: task
Blocked by: 03, and core-framework 03 (Signal writes from any thread)

**What to build:** a Gooey app streams a model response into a Signal from a background task, and the UI shows the growing text, updated at most once per frame, without the app writing any threading code (ADR-0017). Incremental Markdown rendering of that text belongs to the markdown spec.

- [ ] A helper runs a stream off the UI thread and appends text deltas to a Signal.
- [ ] Many deltas arriving within one frame produce a single update at the next frame boundary.
- [ ] Usage, completion and failure are exposed as Signals too, so the UI can show cost and errors.
- [ ] Cancelling the stream stops writes to the Signals.
- [ ] Appending deltas allocates nothing per frame in steady state, checked by a test with a recorded stream.
