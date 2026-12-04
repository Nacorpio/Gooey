# 19: Show children from a Signal Collection

Status: ready-for-agent
Type: task
Blocked by: 16

**What to build:** a Component shows one child Component for each item of a Signal Collection, and each insert, removal and move changes only the children it concerns (ADR-0017). Virtualization arrives with the list in M3.

- [ ] An insert mounts one child, a removal unmounts one child and runs its cleanup, and a move reorders a child without running it again.
- [ ] All other children are untouched: they do not run again and are not reshaped.
- [ ] Changes made from another thread take effect at the next frame boundary, in the order they were made.
- [ ] Unmounting the owning Component unmounts every child and ends its subscription to the collection.
- [ ] Each change is visible as an Invalidation Cause.
- [ ] Exact draw-list assertions on the recording backend cover insert, removal, move and reset.
- [ ] Steady frames after the changes allocate 0 bytes.
- [ ] The guide on state and Signals in `docs/humans/` shows the API as built.
