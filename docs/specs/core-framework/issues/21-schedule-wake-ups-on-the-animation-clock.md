# 21: Schedule wake-ups on the Animation Clock

Status: ready-for-agent
Type: task
Blocked by: 16

**What to build:** a Component asks its window's Animation Clock to wake it at a given time, for timed work such as GIF frames, caret blinking and relative timestamps. The window stays in the On Demand Render Mode and sleeps until the earliest scheduled time (ADR-0007, ADR-0009). Transitions, Springs and Continuous mode arrive in M6 on the same clock.

- [ ] Each window has an Animation Clock, read from the Environment where a Component needs it.
- [ ] A scheduled wake-up runs on the UI thread at the start of a frame, never before its time; the window waits for the earliest one without polling.
- [ ] A wake-up that changes nothing presents no frame.
- [ ] A wake-up can be cancelled, and unmounting a Component cancels the wake-ups it scheduled.
- [ ] A test can pause, slow down and step the clock by hand, and the results are deterministic without real waiting.
- [ ] A window with no pending wake-up and no change presents 0 frames.
- [ ] Rescheduling a repeating wake-up allocates 0 bytes.
- [ ] The Windows platform and the headless platform both implement the wait behind the platform interface (ADR-0016).
- [ ] The guide on the frame loop in `docs/humans/` describes wake-ups.
