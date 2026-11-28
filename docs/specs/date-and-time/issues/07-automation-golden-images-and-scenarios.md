# 07: Automation, golden images and Scenarios

Status: ready-for-agent
Type: task
Blocked by: 02, 03, 04, 06, and core-framework M7 (Automation), not yet ticketed

**What to build:** Stage 1 is closed by Automation, a visual matrix and two Scenarios on dense screens.

- [ ] The Calendar uses the roles `grid` and `gridcell`, with selected, today and blocked states announced (ADR-0008).
- [ ] Values cross Automation as ISO 8601 (`2026-11-28`); Agents select a date with an ISO string.
- [ ] Golden images (WARP) of every Stage 1 state in light, dark and high contrast, each Density, and right-to-left.
- [ ] A Scenario (ADR-0012): a Data Grid of 100,000 rows with a Relative Time column, stepped across a minute boundary: exactly one wake-up per boundary, only visible cells redraw, 0 bytes allocated per frame, and p99 frame time under 8 ms.
- [ ] A Scenario of paging the Calendar quickly through months, at 0 bytes allocated per frame.
