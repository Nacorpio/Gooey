# 09: Golden images, Automation and Scenarios

Status: ready-for-agent
Type: task
Blocked by: 05, 07, 08

**What to build:** proof that the Stage 1 Components look right, are accessible and stay within budget.

- [ ] Golden images (WARP) of the insertion indicator, the drag stack, the marquee, sticky headers and focus, at each Density, right-to-left, light, dark and high contrast.
- [ ] Automation assertions for roles, names, selection and move announcements.
- [ ] A Scenario (ADR-0012): an Item Grid of 100,000 tiles, scrolling and a marquee selection that auto-scrolls across 10,000 tiles.
- [ ] A Scenario: a Sortable List of 100,000 items, dragging with auto-scroll from top to bottom.
- [ ] Both at a p99 frame time under 8 ms and 0 bytes allocated per frame after warm-up.
