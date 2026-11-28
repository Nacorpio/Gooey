# 08: Golden images, Automation and Scenarios

Status: ready-for-agent
Type: task
Blocked by: 03, 04, 05, 06, 07

**What to build:** proof that the Stage 1 Components look right, are accessible and stay within budget.

- [ ] Golden images (WARP) of the diff colors, the slider, the pixel grid and the matrix, at each Density, light, dark, high contrast and right-to-left.
- [ ] Automation assertions for roles, names and values.
- [ ] A Scenario (ADR-0012): comparing two 4K images in under 50 ms off the UI thread, then panning at 400% zoom at a p99 frame time under 8 ms and 0 bytes allocated per frame.
- [ ] A Scenario: scrolling a State Matrix Grid of 5,000 cells at the same budgets.
