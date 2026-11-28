# 01: Tracer: drag to reorder a List Box

Status: ready-for-agent
Type: task
Blocked by: components Waves 1 to 3, not yet ticketed

**What to build:** a user drags one List Box item to a new position and drops it there, through the public drag-and-drop model, end to end.

- [ ] A Drag Session starts when a Draggable passes the drag threshold Token, and carries a Drag Payload with one or more typed formats and the allowed Effects (move, copy, link).
- [ ] Drop Target is a public Behavior that declares the formats it accepts and picks the Effect from the payload, the drop position and the modifier keys.
- [ ] A preview of the dragged item follows the pointer in an Overlay.
- [ ] Reorderable is a public Behavior; a List Box with it turned on reorders its bound, writable Signal Collection on drop.
- [ ] A read-only collection refuses the drop.
- [ ] Esc cancels the drag and restores everything.
- [ ] Tests drive the drag with a scripted sequence of Input Events in the headless window.
