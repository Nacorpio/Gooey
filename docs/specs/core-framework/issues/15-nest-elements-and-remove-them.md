# 15: Nest Elements and remove them

Status: ready-for-agent
Type: task
Blocked by: 14

**What to build:** an app builds a tree of Elements, putting Elements inside other Elements, and removes any of them again together with everything below it. The window stops being a list that only grows. This prepares the ground for function Components (16) and damage tracking (20).

- [ ] An Element can be added to the window or to another Element through the public API, and removed again; removing an Element removes its whole subtree.
- [ ] Elements draw in tree order: a parent before its children, and earlier siblings before later ones. Positions stay absolute, because layout arrives in M3.
- [ ] A handle to a removed Element fails with a clear error and never reads or changes an Element that later reuses its storage.
- [ ] Adding and removing present one frame, however many changes happen before it runs; an idle window still presents 0 frames.
- [ ] Storage freed by removed Elements is reused, so adding and removing the same number of Elements over and over does not grow the Element store (ADR-0003).
- [ ] Steady frames after any sequence of additions and removals allocate 0 bytes.
- [ ] Exact draw-list assertions on the recording backend cover nesting, order and removal.
- [ ] The guide on Elements and Components in `docs/humans/` matches what was built.
