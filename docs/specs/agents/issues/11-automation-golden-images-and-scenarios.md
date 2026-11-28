# 11: Automation, golden images and Scenarios

Status: ready-for-agent
Type: task
Blocked by: 02 to 10, and core-framework M7 (Automation), not yet ticketed

**What to build:** Stage 1 is closed by Automation, a visual matrix and Scenarios at fleet scale.

- [ ] Every view is readable through Automation with roles, states and values (ADR-0008); an Agent cannot answer an approval, grant a permission or stop a Run that is not its descendant.
- [ ] Golden images (WARP) of every Stage 1 Component in light, dark and high contrast, each Density, and right-to-left.
- [ ] Scenarios (ADR-0012): 1,000 concurrent Agents, a Run Timeline of 1,000,000 Spans, and 10,000 events per second, each at 0 bytes allocated per frame and a p99 frame time under 8 ms.
