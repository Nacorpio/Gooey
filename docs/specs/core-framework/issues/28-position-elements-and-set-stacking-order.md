# 28: Position Elements and set stacking order

Status: ready-for-agent
Type: task
Blocked by: 26

**What to build:** an app takes an Element out of the flow of a layout, or offsets it, and chooses which Elements draw on top.

- [ ] Relative, absolute and fixed positioning, with offsets in logical directions.
- [ ] A stacking order that works among siblings and across subtrees as CSS stacking contexts do.
- [ ] Absolute and fixed Elements take no room in their parent's layout.
- [ ] Changing a position or the stacking order lays out and redraws only what it affects.
- [ ] Frames with positioned Elements allocate 0 bytes once warm.
- [ ] The guides in `docs/humans/` show positioning as built.
