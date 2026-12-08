# 56: Track key-to-photon and pointer-to-photon latency

Status: ready-for-agent
Type: task
Blocked by: 50, 48

**What to build:** input latency is measured and kept, as ADR-0012 requires, so a regression is seen in CI.

- [ ] The Frame Timeline records for each frame the time from the oldest Input Event it contains to the present of that frame.
- [ ] A Scenario sends key and pointer input to a window and reports the median and 99th percentile latency, in the same form as the other Scenarios.
- [ ] CI compares the latency with a baseline in `eng/performance-baselines.json`, with the same noise handling as the other gates.
- [ ] `docs/humans/10-developer-tools.md` shows how to read the latency.
