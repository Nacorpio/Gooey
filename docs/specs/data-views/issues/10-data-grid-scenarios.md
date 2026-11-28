# 10: Data Grid Scenarios

Status: ready-for-agent
Type: task
Blocked by: 05, 06, 07

**What to build:** the Stage 1 claims are measured in CI (ADR-0012), each at a p99 frame time under 8 ms and 0 bytes allocated per frame.

- [ ] Scroll 1,000,000 rows by 200 columns vertically and horizontally.
- [ ] Sort 1,000,000 in-memory rows within 300 ms, with frames still presented on time while sorting.
- [ ] Show a dense layout at compact Density with 60 or more visible rows.
- [ ] Each Scenario runs in a headless window with the seeded row generator and reports to the Scenario dashboard.
