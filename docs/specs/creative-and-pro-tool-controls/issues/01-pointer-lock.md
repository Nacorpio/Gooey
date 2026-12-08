# 01: Pointer Lock

Status: ready-for-agent
Type: task
Blocked by: core-framework 46 (pointer events)

**What to build:** drags that never stop at the screen edge.

- [ ] `IPointerLock` is a public seam on the platform interface that hides the pointer, wraps it at screen edges and reports relative deltas.
- [ ] It is released on Esc, on focus loss and when the drag ends.
- [ ] The Windows implementation uses `ClipCursor` and raw input.
- [ ] Tests use a fake `IPointerLock` that scripts deltas, edge wraps and focus loss.
