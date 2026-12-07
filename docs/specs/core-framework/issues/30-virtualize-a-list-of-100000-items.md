# 30: Virtualize a list of 100,000 items

Status: ready-for-human
Type: task
Blocked by: 27, 29

**What to build:** an app shows a Signal Collection of 100,000 items in a scrolling list that builds only the visible ones. Virtualization is part of the layout protocol (ADR-0019), so an Extension can write another virtualized layout.

- [x] The list binds to a Signal Collection and reacts to each insert, removal and move on its own.
- [x] Only visible items and a small margin around them exist as Elements, and their storage is reused.
- [x] Items have an estimated size until measured, and the item at the top of the view stays at the same pixel when sizes above it change.
- [x] An app can scroll to an item by index.
- [x] Virtualization is reached through the public protocol, and the list uses nothing else.
- [x] Scrolling 100,000 items of different heights allocates 0 bytes per frame once warm.
- [x] The ADR of ticket 25 is confirmed or revised by what this ticket learns.
- [x] The guides in `docs/humans/` show the list as built.

## Comments

- **How it was built.** `MountVirtual` returns a Group with a `VirtualListLayout` (or any `IVirtualizingLayout`). The layout reads `LayoutChildren.Viewport` and only the items it needs; reading an index builds the child of that item. `ScrollBy` keeps the item at the top of the view still. A child that leaves the view is hidden and reused through the Signals of a `VirtualItem<T>`. ADR-0028 records the design and the Component reuse it needed for 0 bytes.
- **Public protocol.** `VirtualListLayout` uses only `LayoutChildren` (`Count`, `this[]`, `Viewport`, `ScrollBy`) and `LayoutChild`. The mounting of the Group (`MountVirtual`) uses internal hooks of the store to build, hide and reuse children, as `MountEach` uses the store's internal Group; a Component written on the public API alone could not hide a child, so a hidden-children API is the thing an Extension author would still ask for.
- **Verified here (Linux, recording backend).** `VirtualizationTests` (8 tests): 100,000 items build about 16 children; scrolling 200 times through the list builds no more than 30; scroll to item 5000 puts it at the top; the item at the top keeps its pixel (the test fails when the anchoring is removed); insert, removal and move, and edits before the first layout; a window that draws by stacking contexts (a z-index) draws no hidden child; and 60 scrolled frames, in both directions, allocate exactly 0 bytes. `ScrollingTests` and `PositioningTests` still pass.
- **Not verified here.** The tests that use the default headless fonts need Windows, so the rest of the suite (layout, collections, damage, hot reload and others) did not run on the machine this was built on. The frame packet is now as long as what was drawn, which differs from the count of Elements only when an Element is hidden; the Windows CI run is what checks that nothing else moved.
- **Review findings fixed.** Hidden children were drawn when any Element had a z-index or was positioned, and an edit before the first layout threw; both have tests that fail without the fix. Known limits: an edit hides every child and shows them again at the next pass (correct, but it damages the whole view), spare hidden children are kept at the most the view ever needed, and a `VirtualListLayout` must not be shared between two lists.
- **Not built.** Grids, sticky headers inside a list, and keeping the view when items above it are removed (see ADR-0028).
