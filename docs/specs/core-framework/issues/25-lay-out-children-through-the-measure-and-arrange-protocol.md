# 25: Lay out children through the measure-and-arrange protocol

Status: ready-for-agent
Type: task
Blocked by: 24

**What to build:** an app gives an Element a layout, and its children are measured and placed by it. The protocol is public (ADR-0019), and the first built-in layout, a stack along one axis, is written on that protocol alone, so an Extension can write a layout with the same power.

- [ ] A public protocol measures children within constraints and arranges them in a rectangle, using logical directions (start and end).
- [ ] A stack layout places children one after another along one axis, and uses only public APIs (ADR-0004).
- [ ] A test project writes a layout of its own on the same protocol.
- [ ] The window's size reaches the root, so a resize lays out again.
- [ ] A change lays out only what it affects: an unchanged subtree under unchanged constraints is not measured again, and the Invalidation Cause says why layout ran.
- [ ] Elements whose parent has no layout keep the positions they were given.
- [ ] Layout that settles on the same result presents no new Damage, and a steady frame with layout allocates 0 bytes.
- [ ] An ADR records the shape of the protocol and how virtualization fits inside it, because the shape must be right before 1.0 (ADR-0023).
- [ ] The guides in `docs/humans/` show the protocol as built, including the custom layout example in the extending guide.
