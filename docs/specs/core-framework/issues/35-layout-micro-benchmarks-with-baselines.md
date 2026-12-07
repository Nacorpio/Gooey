# 35: Layout micro-benchmarks with baselines

Status: ready-for-human
Type: task
Blocked by: 26, 27, 28, 30

**What to build:** layout is measured in isolation on dense trees, and CI judges it against recorded baselines (ADR-0012). This meets the "done when" gate of M3.

- [x] BenchmarkDotNet benchmarks cover stack and flexbox layout, wrapped Text, positioning and the virtualized list, on dense trees.
- [x] Each benchmark reports time and allocations; steady layout allocates 0 bytes.
- [ ] Baselines are recorded for the reference machine and the CI runner, with tolerances, following the rules of the spec. The CI runner has them (`github-windows-2025` in `eng/performance-baselines.json`); the reference machine needs `./eng/Measure-Layout.ps1 -Runner reference` run by hand on it, and its output stored.
- [ ] CI runs the benchmarks on every change and fails when a baseline is broken.
- [x] The guides in `docs/humans/` are checked against what M3 built and updated where they differ.
