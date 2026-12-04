# 29: Clip and scroll overflowing content

Status: ready-for-agent
Type: task
Blocked by: 28

**What to build:** content that does not fit an Element is clipped, and the app scrolls it by setting an offset, directly or from a Signal. Wheel, drag and keyboard scrolling arrive with input in M4. Sticky positioning arrives here because it needs scrolling.

- [ ] An Element clips its subtree to its rectangle, including rounded corners, on Direct3D 12 and on the recording backend.
- [ ] A scrolling Element exposes its content size, viewport size and offset, with the offset kept inside the content and usable from a Binding.
- [ ] Scrolling does not measure the content again.
- [ ] Sticky positioning keeps an Element in view while its section scrolls.
- [ ] Layout and scrolling use logical directions, so a right-to-left subtree starts at the other edge.
- [ ] A scrolled frame allocates 0 bytes.
- [ ] Golden images on WARP cover clipping and sticky positioning.
- [ ] The guides in `docs/humans/` show scrolling as built.
