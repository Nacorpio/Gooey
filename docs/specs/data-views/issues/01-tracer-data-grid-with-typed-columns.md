# 01: Tracer: a Data Grid with typed columns

Status: ready-for-agent
Type: task
Blocked by: core-framework 04 (Signal Collections), core-framework M3 (layout), not yet ticketed, and components Wave 1

**What to build:** an app binds a Signal Collection of its records to a Data Grid with hand-written typed columns, and scrolls through a million rows at 0 bytes per frame.

- [ ] A column definition has a header, a value accessor, a cell template and a width; accessors are `static` lambdas, never reflection, and reading a value neither boxes nor allocates.
- [ ] The grid reads rows from a Signal Collection and reacts to each insert, removal and move on its own.
- [ ] Rows are virtualized at a fixed height, and cells are recycled Elements in the struct-of-arrays store (ADR-0003).
- [ ] Text cells draw with the built-in text template.
- [ ] Scrolling 1,000,000 rows allocates 0 bytes per frame.
- [ ] Tests use a headless window, the recording backend and a seeded row generator, and assert which cells are drawn where.
