# 45: Style resolution benchmarks and the allocation gate

Status: ready-for-agent
Type: task
Blocked by: 41, 42, 43

**What to build:** the M5 gate: Style resolution has benchmark baselines in CI, and styled windows allocate nothing in steady frames (ADR-0005, ADR-0012).

- [x] BenchmarkDotNet micro-benchmarks cover resolving a Theme into tables, a state change, a Variant change and a Theme Variant switch, with baselines in `eng/performance-baselines.json`.
- [x] A dense Scenario of 5,000 stateful Elements in two Variants measures 0 bytes allocated on both threads in steady frames and after a state change.
- [x] A regression past the gate fails CI.
- [ ] Results are compared with the other frameworks in the way ADR-0012 asks, or a written reason is given in the ticket.

## Comments

Done in this change, except the timing baselines and the comparison:

- `StyleBenchmarks` (`ResolveTheme`, `ChangeState`, `ChangeStyleVariant`, `SwitchThemeVariant`) run in the existing benchmarks app, so `eng/Measure-Layout.ps1` gates their allocation (exactly 0 B, except `ResolveTheme`, which has a limit of 16 KiB in `allocatedBytesLimits`, about 12 KB measured) and compares their time with the base commit. `--allocations` covers them too, on any machine.
- `Gooey.Scenarios --styles` (`StyleGrid`, 5,000 Boxes in two Style Variants) sums the UI-thread and render-thread bytes of steady frames and of frames after a state change, a Style Variant change and a Theme Variant switch, and exits with 1 when any is not 0 or a change presents no frame. CI runs it after publishing the Scenarios.
- `StyleAllocationTests` assert 0 UI-thread bytes for the same changes on any machine.
- **Timing baselines are not recorded yet.** They must come from the `github-windows-2025` runner, which cannot be reached from this session; `Measure-Layout.ps1` warns for a benchmark without a baseline and prints the lines to store, so they are recorded from the first CI run.
- **Comparison with other frameworks:** the repository has no Avalonia, WPF or Electron harness yet (ADR-0012 asks for them as one shared effort), so a styling-only comparison would be a harness of its own. Left for that harness; no number is claimed for the other frameworks here.
