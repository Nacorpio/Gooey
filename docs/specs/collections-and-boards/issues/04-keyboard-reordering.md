# 04: Keyboard reordering

Status: ready-for-agent
Type: task
Blocked by: 03

**What to build:** keyboard and screen reader users reorder items as easily as mouse users.

- [ ] Alt+Up and Alt+Down move the focused item, through the Move Handler.
- [ ] Grab mode: Space picks the item up, the arrows move it, Space drops it and Esc cancels.
- [ ] Each step is announced through a Live Region, for example "Moved to position 3 of 12".
- [ ] Both are Commands, so users can rebind them.
- [ ] Focus stays on the moved item; a refused move returns focus to it in its old place.
