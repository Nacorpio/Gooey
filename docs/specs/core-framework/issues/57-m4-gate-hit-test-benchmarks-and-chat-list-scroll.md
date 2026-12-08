# 57: M4 gate: hit-test benchmarks and the Chat List scroll Scenario

Status: ready-for-agent
Type: task
Blocked by: 49, 53

**What to build:** M4 is done when the CI gate of the milestone passes: hit testing has baselines, and scrolling 100,000 messages allocates nothing.

- [ ] BenchmarkDotNet benchmarks cover hit testing in a dense tree (5,000 Elements, nested and clipped) and route dispatch with Interceptors and Behaviors, with baselines in `eng/performance-baselines.json` and a zero-allocation limit.
- [ ] A Scenario scrolls a virtualized list of 100,000 messages by wheel and by pointer movement, and CI fails when a frame allocates more than 0 bytes.
- [ ] The gate also checks that idle input (no event) draws 0 frames and costs nothing.
- [ ] `docs/humans/04-input.md` is checked against the real API: every code sample compiles in a test or is marked as a sketch.
