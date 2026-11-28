# 02: Scrub Field

Status: ready-for-agent
Type: task
Blocked by: 01, components Wave 2 (Number Box), viewers-and-canvas 05 (Undo Stack), unitsnet-extension

**What to build:** a number field changed by dragging its label, with one undo per drag.

- [ ] Dragging the label changes the value through `IPointerLock`; Shift is fine and Ctrl is coarse, with step Tokens.
- [ ] Clicking switches to typing; units come from the unitsnet extension.
- [ ] Each drag is one Undo Stack entry.
- [ ] Automation exposes the Value pattern with its unit.
- [ ] Tests drive drags with scripted Input Events and the fake `IPointerLock`.
