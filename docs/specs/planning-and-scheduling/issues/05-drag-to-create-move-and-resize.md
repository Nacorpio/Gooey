# 05: Drag to create, move and resize

Status: ready-for-agent
Type: task
Blocked by: 03, 04, collections-and-boards 03 (Move Handler), viewers-and-canvas 05 (Undo Stack)

**What to build:** users plan by dragging, with a preview and one undo per change.

- [ ] Dragging over empty time creates an event; dragging an event moves it; dragging its edge resizes it.
- [ ] Drags use the Drag Session and the Move Handler; the preview is checked by `IScheduleRules` before the app commits.
- [ ] Each change is one Undo Stack entry.
- [ ] Tests use scripted Input Events and a fake `IScheduleRules`, and check the preview and the undo history.
