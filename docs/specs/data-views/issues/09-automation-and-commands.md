# 09: Automation and Commands

Status: ready-for-agent
Type: task
Blocked by: 07, and core-framework M7 (Automation), not yet ticketed

**What to build:** screen readers hear each cell with its header and position, and Agents work with a huge grid through Commands and a windowed snapshot (ADR-0008, ADR-0010).

- [ ] Roles `grid` and `table`, with row and column counts; each cell is announced with its column header and position.
- [ ] The Automation Snapshot covers the visible cells and reports the totals.
- [ ] `grid.sort` and `grid.goTo(row, column)` are Commands with a safe Command Risk.
- [ ] Tests assert on the Automation Tree, the announcements and both Commands.
