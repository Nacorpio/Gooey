# 11: Chat List Scenarios

Status: ready-for-agent
Type: task
Blocked by: 04, 07, 10, and animated-images 09 (Chat List GIF Scenario)

**What to build:** every claim of the Chat List is measured in CI (ADR-0012), each within a p99 frame time under 8 ms and 0 bytes allocated per frame.

- [ ] Scroll 100,000 messages at normal Density, and in the spike's dense four-column layout.
- [ ] Stream an Agent response while 30 GIFs play.
- [ ] Prepend 50 pages of history while scrolling, with zero anchor movement.
- [ ] Jump to an unloaded message 50,000 messages back, under 100 ms to the first frame.
- [ ] Load 1,000,000 messages within the memory budget from ticket 10.
- [ ] Each Scenario runs in a headless window with a fake Message Source and the seeded generator, and reports to the Scenario dashboard.
