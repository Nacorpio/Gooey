# 09: Golden images, Automation and Scenario

Status: ready-for-agent
Type: task
Blocked by: 04, 06, 07, 08

**What to build:** proof that Stage 1 looks right, is accessible and stays within budget.

- [ ] Golden images (WARP) of the picker in HSV and OKLCH modes, the gamut boundaries, the Color Field and the Contrast Checker, at each Density, light, dark, high contrast and right-to-left.
- [ ] Automation assertions for roles, names and CSS color values.
- [ ] A Scenario (ADR-0012): dragging the area thumb in OKLCH mode while the gamut boundary redraws on every hue change, at a p99 frame time under 8 ms and 0 bytes allocated per frame after warm-up.
