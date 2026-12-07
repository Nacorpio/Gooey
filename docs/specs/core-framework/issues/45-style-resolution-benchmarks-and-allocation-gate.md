# 45: Style resolution benchmarks and the allocation gate

Status: ready-for-agent
Type: task
Blocked by: 41, 42, 43

**What to build:** the M5 gate: Style resolution has benchmark baselines in CI, and styled windows allocate nothing in steady frames (ADR-0005, ADR-0012).

- [ ] BenchmarkDotNet micro-benchmarks cover resolving a Theme into tables, a state change, a Variant change and a Theme Variant switch, with baselines in `eng/performance-baselines.json`.
- [ ] A dense Scenario of 5,000 stateful Elements in two Variants measures 0 bytes allocated on both threads in steady frames and after a state change.
- [ ] A regression past the gate fails CI.
- [ ] Results are compared with the other frameworks in the way ADR-0012 asks, or a written reason is given in the ticket.
