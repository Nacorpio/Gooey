# 54: Flight Recorder

Status: ready-for-agent
Type: task
Blocked by: None (can start immediately)

**What to build:** the last few seconds of the Frame Timeline are always kept, and saved when a frame misses its budget, so a developer sees what led to it (ADR-0011).

- [ ] The Flight Recorder keeps the last configured seconds of frame records without allocating after start-up.
- [ ] When a frame misses its budget, the recorder saves its contents once, with the missed frame marked, to a file in a configured folder. A burst of misses is saved as one file, and the number of files kept is limited.
- [ ] Saving happens off the UI and render threads, and never delays a frame.
- [ ] The file can be read back by a public API and by tests, and has a documented format that does not change without a version.
- [ ] A headless test makes a frame miss its budget with a manual time source and checks the saved content.
- [ ] `docs/humans/10-developer-tools.md` explains the recorder.
