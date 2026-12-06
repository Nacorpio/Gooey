# 28: Position Elements and set stacking order

Status: resolved
Type: task
Blocked by: 26

**What to build:** an app takes an Element out of the flow of a layout, or offsets it, and chooses which Elements draw on top.

- [x] Relative, absolute and fixed positioning, with offsets in logical directions.
- [x] A stacking order that works among siblings and across subtrees as CSS stacking contexts do.
- [x] Absolute and fixed Elements take no room in their parent's layout.
- [x] Changing a position or the stacking order lays out and redraws only what it affects.
- [x] Frames with positioned Elements allocate 0 bytes once warm.
- [x] The guides in `docs/humans/` show positioning as built.

## Comments

- New types: `Positioning` (`Static`, `Relative`, `Absolute`, `Fixed`) and `PositionOffsets` (`Start`, `Top`, `End`, `Bottom`, each optional). `Element` and `Box` gained `Positioning`, `Offsets` and `ZIndex`. Invalidation Causes: `PositioningChanged` and `StackingOrderChanged`. ADR-0028 and the glossary (Positioning, Stacking Order) record them.
- Out-of-flow Elements are skipped by the child stack, so no layout sees them. A placement pass runs after the layout pass, only when something that matters to it changed. Relative shifts are applied where `ElementStore` stores a placed rectangle.
- The draw list is written in tree order when no Element is positioned or has a z-index, and from a paint order that is rebuilt lazily otherwise. Both are arrays sized with the store.
- Expected values follow CSS positioning and stacking contexts, derived by hand from the specification; no tool compared them with a browser this time.
- Simplifications: an axis with no offsets keeps the given position as the static position of an absolute Element; fixed is relative to the window and ignores transforms (none exist yet); a z-index counts only on positioned Elements and children of an Element with a Layout.
- Not covered: damage is whole-subtree when the stacking order changes, and no scenario measured frame times with positioned Elements. Zero-allocation is tested with `GC.GetAllocatedBytesForCurrentThread` over 20 frames of a window with 20 positioned Elements. The suite was not run on Windows here: the tests of this ticket ran on Linux with a fake font system, and the existing layout tests that run there give the same results as before.
