# 15: Nest Elements and remove them

Status: resolved
Type: task
Blocked by: 14

**What to build:** an app builds a tree of Elements, putting Elements inside other Elements, and removes any of them again together with everything below it. The window stops being a list that only grows. This prepares the ground for function Components (16) and damage tracking (20).

- [x] An Element can be added to the window or to another Element through the public API, and removed again; removing an Element removes its whole subtree.
- [x] Elements draw in tree order: a parent before its children, and earlier siblings before later ones. Positions stay absolute, because layout arrives in M3.
- [x] A handle to a removed Element fails with a clear error and never reads or changes an Element that later reuses its storage.
- [x] Adding and removing present one frame, however many changes happen before it runs; an idle window still presents 0 frames.
- [x] Storage freed by removed Elements is reused, so adding and removing the same number of Elements over and over does not grow the Element store (ADR-0003).
- [x] Steady frames after any sequence of additions and removals allocate 0 bytes.
- [x] Exact draw-list assertions on the recording backend cover nesting, order and removal.
- [x] The guide on Elements and Components in `docs/humans/` matches what was built.

## Comments

- Public API: `Box`, `Text` and the new `Element` handle each offer `AddBox`, `AddText` and `Remove`; `Box` and `Text` convert to `Element`, which is what function Components (16) can return.
- An Element ID is an index and a generation. The Element store links the tree through index columns, with index 0 as the root, and reuses freed indices from a free list. A `Text` keeps its glyph array for the next `Text` at the same index.
- Draw order is tree order, walked through the links, so building a frame needs no stack and allocates nothing.
- Not covered: moving or reordering an existing Element. Ticket 19 needs it for Signal Collection moves.
