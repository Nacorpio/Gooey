# 08: Key Bindings as data

Status: ready-for-agent
Type: task
Blocked by: 06

**What to build:** Key Bindings are data that map a key chord to a Command name, so an app ships defaults and users can change them. Delivering key presses to these bindings is part of M4; this ticket covers the data and its resolution.

- [ ] A Key Binding maps a key chord, including multi-key chords, to a Command name and optional arguments.
- [ ] A set of Key Bindings loads from data and resolves a chord to its Command.
- [ ] A binding to a Command name that is not registered is reported.
- [ ] Two bindings for the same chord in the same scope are reported as a conflict.
- [ ] Tests cover loading, resolution, unknown Commands and conflicts.
