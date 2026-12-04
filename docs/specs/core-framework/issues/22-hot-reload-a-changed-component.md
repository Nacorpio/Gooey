# 22: Hot Reload a changed Component

Status: ready-for-agent
Type: task
Blocked by: 16, 18

**What to build:** a developer edits a Component while a debug build runs, and the window shows the change without a restart, through .NET Hot Reload (ADR-0018).

- [ ] After a code update, the affected Components are unmounted and mounted again with the same props, and the window presents the result.
- [ ] App state held in Signals outside the changed Component survives the reload.
- [ ] Cleanup of the replaced Components runs, so reloading repeatedly leaves no extra Elements, subscriptions or wake-ups.
- [ ] A Component that throws after an update leaves the app running and reports the error; the next successful update recovers.
- [ ] A release build and a NativeAOT publish contain no Hot Reload cost: no extra bookkeeping per Element or per frame.
- [ ] Tests trigger the update path directly in a headless window; one manual check with a running debug build is recorded in this file.
- [ ] The guide on developer tools in `docs/humans/` describes Hot Reload and what survives it.
