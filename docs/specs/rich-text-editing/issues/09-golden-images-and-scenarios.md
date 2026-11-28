# 09: Golden images and Scenarios

Status: ready-for-agent
Type: task
Blocked by: 03, 04, 05, 06, 07, 08

**What to build:** the Rich Text Box is verified visually and stays within the frame budget.

- [ ] Golden images (WARP) of formatted text, the caret and selection, at each Density, light, dark, high contrast and right-to-left, including mixed-direction lists.
- [ ] Scenario: typing at 20 keys per second at the end of a 500-paragraph Rich Text Box with nested lists and code blocks, at a p99 frame time under 8 ms and 0 bytes allocated per frame after warm-up.
- [ ] Scenario: pasting a 1 MB HTML page, with sanitizing under 100 ms.
