# 05: Column sizing, reordering, pinning and the stored layout

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** users arrange columns the way they like, and the grid remembers it.

- [ ] Dragging a header edge resizes a column; double-clicking it auto-fits to a sample of the visible rows.
- [ ] Dragging a header reorders columns; columns can be pinned to either side.
- [ ] Columns can be hidden and shown through Commands and Automation; the column chooser Popover follows in Stage 2.
- [ ] The layout (order, widths, hidden and pinned columns, sort) is stored per user through the settings store and restored.
- [ ] Tests drive each gesture in a headless window and restore a stored layout through a fake settings store.
