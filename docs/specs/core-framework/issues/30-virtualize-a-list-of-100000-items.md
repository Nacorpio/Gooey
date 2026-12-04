# 30: Virtualize a list of 100,000 items

Status: ready-for-agent
Type: task
Blocked by: 27, 29

**What to build:** an app shows a Signal Collection of 100,000 items in a scrolling list that builds only the visible ones. Virtualization is part of the layout protocol (ADR-0019), so an Extension can write another virtualized layout.

- [ ] The list binds to a Signal Collection and reacts to each insert, removal and move on its own.
- [ ] Only visible items and a small margin around them exist as Elements, and their storage is reused.
- [ ] Items have an estimated size until measured, and the item at the top of the view stays at the same pixel when sizes above it change.
- [ ] An app can scroll to an item by index.
- [ ] Virtualization is reached through the public protocol, and the list uses nothing else.
- [ ] Scrolling 100,000 items of different heights allocates 0 bytes per frame once warm.
- [ ] The ADR of ticket 25 is confirmed or revised by what this ticket learns.
- [ ] The guides in `docs/humans/` show the list as built.
