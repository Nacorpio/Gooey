# 20: Redraw only damaged regions

Status: ready-for-agent
Type: task
Blocked by: 15

**What to build:** when something changes, the window redraws only the part of the screen that changed, and keeps the rest. A dense window with one changing Element costs about as much as that Element.

- [ ] Changing, adding, removing or reordering an Element damages the regions it covered before and covers after.
- [ ] The frame packet carries the damage regions, and both Direct3D 12 surfaces and the recording backend honor them.
- [ ] A frame drawn with damage tracking is pixel-identical on WARP to a full redraw of the same Elements, including overlapping, translucent and antialiased edges.
- [ ] A resize, a background change or a lost surface redraws everything.
- [ ] Many scattered changes are merged, or fall back to a full redraw when that is cheaper.
- [ ] Each Invalidation Cause names the Element it concerns as well as the reason (ADR-0011).
- [ ] Tests assert exactly on damage regions through the recording backend.
- [ ] Frames allocate 0 bytes on both threads.
- [ ] The guides on rendering and the frame loop in `docs/humans/` describe damage tracking.
