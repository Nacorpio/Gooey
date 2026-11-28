# 07: Golden images and Scenarios

Status: ready-for-agent
Type: task
Blocked by: 02, 03, 04, 05, 06

**What to build:** the text display helpers are verified visually and stay within the frame budget on dense screens.

- [ ] Golden images (WARP) of each truncation mode, Highlighted Text, Truncated Text with Keep Match Visible and Expandable Text, at each Density, light, dark, high contrast and right-to-left.
- [ ] Scenario: typing a query that filters and highlights 100,000 items in a virtualized list with Fuzzy matching.
- [ ] Scenario: resizing a window with 10,000 rows of Middle- and Path-truncated text.
- [ ] Scenario: expanding and collapsing 50 Expandable Texts in a Chat List while it scrolls.
- [ ] Each Scenario runs at a p99 frame time under 8 ms and 0 bytes allocated per frame after warm-up.
