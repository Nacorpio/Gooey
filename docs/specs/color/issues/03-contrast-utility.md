# 03: `Contrast` utility

Status: resolved
Type: task
Blocked by: 01

**What to build:** one contrast calculation that every tool shares.

- [x] `Contrast` is a public utility in the core that returns the WCAG 2.2 contrast ratio of two colors.
- [x] It reports AA and AAA results for normal and large text.
- [x] It returns the APCA Lc value, documented as informational.
- [x] Semi-transparent foregrounds are composited over the background first.
- [x] Tests check WCAG 2.2 examples and published APCA test pairs: the constants and formulas were checked against the reference implementation (APCA-W3 0.0.98G-4g), and seven of its listed pairs are tested.
