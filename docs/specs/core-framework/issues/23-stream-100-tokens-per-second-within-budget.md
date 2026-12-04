# 23: Stream 100 tokens per second within budget

Status: ready-for-agent
Type: task
Blocked by: 18, 20, 21

**What to build:** a Scenario in which a background task streams text into one Text on a dense screen at 100 tokens per second, with its budget judged in CI (ADR-0012). This closes M2.

- [ ] The Scenario runs a dense window of Components in the headless window, with one Text bound to a Signal that another thread writes at 100 tokens per second.
- [ ] The Scenario drives time through the Animation Clock, so the number of tokens and frames is deterministic.
- [ ] Only the changed Text is shaped, and only its region is redrawn; no other Element is reshaped or laid out again.
- [ ] The 99th percentile frame time is under 8 ms, judged against a baseline from the same runner type with a tolerance, as the spec states; the first calibrated number on the reference machine is recorded.
- [ ] Frames without new text allocate 0 bytes. The bytes allocated by a frame with new text are measured, recorded as an exact gate, and explained in this file.
- [ ] CI runs the Scenario on every change and fails when the budget is broken.
- [ ] The guides in `docs/humans/` that describe Components, state, rendering and the frame loop are checked against what M2 built, and updated where they differ.
