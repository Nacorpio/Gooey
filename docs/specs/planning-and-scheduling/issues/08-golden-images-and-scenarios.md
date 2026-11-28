# 08: Golden images and Scenarios

Status: ready-for-agent
Type: task
Blocked by: 01, 02, 03, 04, 05, 06, 07

**What to build:** the Scheduler and Time Axis are verified visually and stay within the frame budget on busy schedules.

- [ ] Golden images (WARP) of the Day, Work Week, Week and Month views and the Time Axis at each Density, light, dark, high contrast and right-to-left.
- [ ] Scenario: a Week view with 2,000 heavily overlapping events while one is dragged across days.
- [ ] Scenario: zooming the Time Axis from years to minutes across 10 years of ticks.
- [ ] Each Scenario runs at a p99 frame time under 8 ms and 0 bytes allocated per frame after warm-up.
