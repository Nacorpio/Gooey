# 02: Selection and caret movement

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** the user moves the caret and selects text and nodes across blocks, in both directions.

- [ ] Text Selection (anchor and head) and Node Selection, mapped through every Step.
- [ ] Arrow keys, Home, End, Ctrl+arrow word moves, Page Up and Page Down, Shift to extend, and Ctrl+A.
- [ ] Each block resolves its direction from its first strong character or a `dir` attribute; the caret moves visually by default and logically as an option.
- [ ] Tests drive the selection with scripted Input Events over Latin, Arabic and Hebrew paragraphs and mixed-direction lists.
