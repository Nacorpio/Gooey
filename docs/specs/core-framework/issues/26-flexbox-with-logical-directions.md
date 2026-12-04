# 26: Flexbox with logical directions

Status: ready-for-agent
Type: task
Blocked by: 25

**What to build:** an app builds app shells and chat layouts with flexbox as known from CSS, written with start and end so the same code mirrors for Arabic and Hebrew.

- [ ] Row and column directions, grow, shrink, basis, wrapping onto new lines, gap, padding, margin, alignment and justification, and minimum and maximum sizes.
- [ ] Every API uses logical directions; no public member says left or right.
- [ ] A flow direction on a subtree mirrors the layout for right-to-left.
- [ ] Expected rectangles in tests come from what CSS does with the same input, including cases where shrinking meets a minimum size.
- [ ] Flexbox uses only the public protocol.
- [ ] Layout of a dense window of nested flex Elements allocates 0 bytes once warm.
- [ ] The guides in `docs/humans/` show flexbox as built.
