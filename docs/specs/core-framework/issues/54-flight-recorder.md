# 54: Flight Recorder

Status: resolved
Type: task
Blocked by: None (can start immediately)

**What to build:** the last few seconds of the Frame Timeline are always kept, and saved when a frame misses its budget, so a developer sees what led to it (ADR-0011).

- [x] The Flight Recorder keeps the last configured seconds of frame records without allocating after start-up.
- [x] When a frame misses its budget, the recorder saves its contents once, with the missed frame marked, to a file in a configured folder. A burst of misses is saved as one file, and the number of files kept is limited.
- [x] Saving happens off the UI and render threads, and never delays a frame.
- [x] The file can be read back by a public API and by tests, and has a documented format that does not change without a version.
- [x] A headless test makes a frame miss its budget with a manual time source and checks the saved content.
- [x] `docs/humans/10-developer-tools.md` explains the recorder.

## Comments

- **Public API:** `FlightRecorder(timeline, options)` with `Saved` and `LastError`, `FlightRecorderOptions` (`Folder`, `Duration` 5 s, `FrameBudget` 1/60 s, `Settle` 500 ms, `MaxFiles` 10), `WindowOptions.FlightRecorder` and `Window.FlightRecorder`, and `FlightRecording.Read`/`Parse` (version 1, JSON, no reflection).
- **Miss:** a frame misses when its UI time or its render time is over the budget. The first miss of a burst starts the wait; later misses within `Settle` join it.
- **Cost:** checking a frame is a comparison, and a lock only on a miss. The file is written on a thread of its own, created with the recorder. Allocation on the frame threads was reasoned, not measured: no allocation test exists for it yet.
- **Reach:** a file holds the frames of the timeline ring (512) whose timestamp is within `Duration` before the first miss.
- **Disposing:** a miss still waiting is saved at once. A failed save (folder not writable) is kept in `LastError` and never reaches the frame threads.
- **Not built:** a trigger from other sources than the frame budget (a Command, a hotkey), and the Inspector showing the saved files.
