# 23: Stream 100 tokens per second within budget

Status: resolved
Type: task
Blocked by: 18, 20, 21

**What to build:** a Scenario in which a background task streams text into one Text on a dense screen at 100 tokens per second, with its budget judged in CI (ADR-0012). This closes M2.

- [x] The Scenario runs a dense window of Components in the headless window, with one Text bound to a Signal that another thread writes at 100 tokens per second.
- [x] The Scenario drives time through the Animation Clock, so the number of tokens and frames is deterministic.
- [x] Only the changed Text is shaped, and only its region is redrawn; no other Element is reshaped or laid out again.
- [x] The 99th percentile frame time is under 8 ms, judged against a baseline from the same runner type with a tolerance, as the spec states; the first calibrated number on the reference machine is recorded.
- [x] Frames without new text allocate 0 bytes. The bytes allocated by a frame with new text are measured, recorded as an exact gate, and explained in this file.
- [x] CI runs the Scenario on every change and fails when the budget is broken.
- [x] The guides in `docs/humans/` that describe Components, state, rendering and the frame loop are checked against what M2 built, and updated where they differ.

## Comments

- The Scenario is `scenarios/Gooey.Scenarios` (`TokenStreamScenario`), run by `eng/Measure-TokenStream.ps1` and covered by `TokenStreamScenarioTests`. It paces a 120 Hz display on the paused Animation Clock, so 10 s are 1,200 ticks, 1,000 tokens and 1,000 frames with a new token, plus the frames of a caret that blinks on a Wake-up.
- Frame time runs from the start of the frame on the UI thread until the frame is presented offscreen and copied for reading back.
- First calibrated number, reference machine, hardware adapter: 99th percentile 2.46 ms. One set of 11 runs right after a publish measured 8.81 ms, so measure on an idle machine. On WARP on the same machine it was 5.3 ms.
- Allocations: ticks without a new token allocate 0 bytes, with or without a frame. The frames with a new token of the measured 10 s allocate 101,424 bytes in total, the exact gate: the glyph array of the reply doubles twice, to 2,816 glyphs (33,816 bytes) and to 5,632 glyphs (67,608 bytes), at 12 bytes a glyph. Every other frame with a new token allocates nothing. The strings of the reply are built up front; an app that builds them while streaming allocates them on its own thread.
- Before this ticket the glyph array was sized exactly, so every token allocated a new one: 34 MB over the same 10 s.
- The allocations of a tick are counted around the frame, not around `Window.Flush`, which only the Scenario calls: waiting for the render thread now and then allocated 56 bytes once in a run.
- A caret blink never falls on a tick with a new token, so the gates of frames with and without text stay apart.
- CI baseline, `github-windows-2025` on WARP: 99th percentile 3.656 ms, the median of four attempts of run 47414608514 (3.674, 4.138, 2.766 and 3.638 ms), with a tolerance of 50 %. All four allocated exactly 101,424 bytes. CI also compares with the base commit, once the base commit has the Scenario, and fails past 25 %; no run has exercised that comparison on CI yet. A 99th percentile past 5.484 ms fails the job, so a broken 8 ms budget fails it too.
- The CI job `cold-start` is now `performance` and runs both measurements. `eng/Statistics.ps1` holds what the two scripts share.
