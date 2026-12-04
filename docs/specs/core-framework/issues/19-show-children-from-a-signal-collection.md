# 19: Show children from a Signal Collection

Status: resolved
Type: task
Blocked by: 16

**What to build:** a Component shows one child Component for each item of a Signal Collection, and each insert, removal and move changes only the children it concerns (ADR-0017). Virtualization arrives with the list in M3.

- [x] An insert mounts one child, a removal unmounts one child and runs its cleanup, and a move reorders a child without running it again.
- [x] All other children are untouched: they do not run again and are not reshaped.
- [x] Changes made from another thread take effect at the next frame boundary, in the order they were made.
- [x] Unmounting the owning Component unmounts every child and ends its subscription to the collection.
- [x] Each change is visible as an Invalidation Cause.
- [x] Exact draw-list assertions on the recording backend cover insert, removal, move and reset.
- [x] Steady frames after the changes allocate 0 bytes.
- [x] The guide on state and Signals in `docs/humans/` shows the API as built.

## Comments

- Public API: `MountEach(items, component)` on `Window`, `Element`, `Box`, `Text` and `ComponentSetup`, where the Component takes the item as its props. It returns a new Group that holds the children.
- Added for it, and usable on their own: the Group Element (`AddGroup` on the same five types), `Element.MoveBefore`, `Element.MoveToEnd`, `Element.IsRemoved` and `SignalCollection<T>.Clear`. A reset is `Clear` and `Add` inside a batch; there is no reset change kind.
- Fixed in `SignalCollection<T>`: a subscriber that subscribes during a batch or a report is no longer told about edits made before it subscribed, and a subscriber that throws no longer drops the changes still to be reported.
- A replaced item unmounts its child and mounts a new one. Children follow the items in draw order only; their positions stay as built until layout (M3).
- Depends on ticket 18: an edit from another thread takes effect at the next frame boundary, but does not request that frame until ticket 18 wakes the window for queued writes. The test invalidates the window itself.
