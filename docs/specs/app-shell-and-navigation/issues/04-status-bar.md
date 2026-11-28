# 04: Status Bar

Status: ready-for-agent
Type: task
Blocked by: components Wave 1

**What to build:** a Status Bar that shows the app's state, acts on click, overflows gracefully and announces only what matters.

- [ ] Leading, Center and Trailing Slots; items are text, Icon Buttons, progress or Badges, and can run Commands.
- [ ] Items have a priority; when space runs out the lowest-priority items leave first. Until commands-and-menus Stage 1 exists they are hidden and kept in the Automation Tree; afterwards they appear in an overflow menu.
- [ ] Items marked as live regions are announced politely; other changes are not.
- [ ] Follows Density; its height is a Token; its alignment uses the same Style properties as the Title Bar.
- [ ] Each item is bound to a Signal, so a change redraws only that item.
- [ ] Tests cover overflow at several widths, Commands, live announcements and Signal updates.
