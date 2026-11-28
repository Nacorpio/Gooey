# 02: Overflow Behavior and Overflow Bar

Status: ready-for-agent
Type: task
Blocked by: components Wave 3 (Menu), not yet ticketed

**What to build:** items that do not fit move into a "more" Menu, least important first, through a Behavior that toolbars, breadcrumbs and tab strips can share.

- [ ] A public Overflow Behavior measures items, ranks them by priority and moves those that do not fit into a "more" Menu.
- [ ] Items move back as space grows, without flicker at the boundary.
- [ ] The Overflow Bar is a plain Component on the Behavior.
- [ ] The "more" button and the moved items are reachable from the keyboard and announced through Automation.
- [ ] Resizing allocates nothing per frame after warm-up.
- [ ] Golden images cover each width step, left-to-right and right-to-left.
