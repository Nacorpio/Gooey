# 06: Golden images, Automation and Scenarios

Status: ready-for-agent
Type: task
Blocked by: 02, 03, 04, 05

**What to build:** the Stage 1 Components are verified visually and stay within the frame budget on dense screens.

- [ ] Golden images (WARP) of every Status Indicator form with every built-in Kind, the Animated Number and the Live Value, at each Density, light, dark, high contrast and right-to-left.
- [ ] Automation assertions on Kind names, timestamps and staleness.
- [ ] Scenario: 10,000 Status Indicators and 1,000 Animated Numbers updating from a 1,000 Hz feed.
- [ ] Scenario: 2,000 Live Values whose age ticks every second.
- [ ] Each Scenario runs at a p99 frame time under 8 ms and 0 bytes allocated per frame after warm-up.
