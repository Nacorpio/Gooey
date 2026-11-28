# 02: Tracer: Text View

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** a read-only view that shows a large text with line numbers, end to end.

- [ ] The Text View in the new `Gooey.Code` package virtualizes lines and shapes only visible lines.
- [ ] Shaped lines are cached by content hash and style runs.
- [ ] A gutter shows line numbers.
- [ ] Selection and copy come from the core Text editing milestone.
- [ ] The Text View exposes the Text pattern with ranges and the caret.
