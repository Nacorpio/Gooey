# 03: Fill tracer

Status: ready-for-agent
Type: task
Blocked by: 01, 02, and core-framework M3 (tickets 24 to 35)

**What to build:** the first path on screen: a solid fill drawn by the approach the probe chose, end to end.

- [ ] An Element draws a `Path` with a solid fill, using non-zero or even-odd rule.
- [ ] The recording backend shows the path draw with its geometry, rule and paint.
- [ ] On WARP, the result matches golden images of shapes that differ by fill rule (a star, a ring, overlapping contours) within the golden-image tolerance.
- [ ] Antialiasing is gamma-correct, like text.
- [ ] Drawing an unchanged path allocates 0 bytes per frame.
