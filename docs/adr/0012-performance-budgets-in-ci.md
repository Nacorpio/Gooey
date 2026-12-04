---
status: accepted
---

# Performance is measured against budgets in CI

Performance is Gooey's main reason to exist, so it is measured on every change instead of when someone remembers. There are two levels. Micro-benchmarks (BenchmarkDotNet) cover hot code in isolation: layout, text shaping, Style resolution, hit testing, Animation advancing. Scenario benchmarks run real Components in a headless window and measure them with the Frame Timeline of ADR-0011, so benchmarks and production diagnostics use the same numbers. Each scenario has a Performance Budget, and CI fails when a change breaks a budget or regresses clearly against the stored baseline.

## Initial scenarios

| Scenario | Budget (to be calibrated on reference hardware) |
| --- | --- |
| Scroll a Chat List of 100,000 messages | p99 frame time under 8 ms, 0 bytes allocated per frame |
| Stream an Agent response at 100 tokens per second | p99 frame time under 8 ms, no full-message relayout |
| Animate 5,000 Elements with Springs | p99 frame time under 16 ms |
| Cold start to first frame (NativeAOT) | under 150 ms |
| Idle window | 0 frames drawn, memory under 50 MB |
| Key press to presented frame | input-to-photon latency measured and tracked |

## Consequences

- Budgets are calibrated on fixed reference hardware; CI runners are noisy, so regressions are judged against a baseline from the same runner type, and timing gates use a tolerance while allocation gates are exact. Where machines of one runner type differ more than that tolerance can hide, as GitHub's do, CI also measures the base commit on the same machine and judges the difference.
- The same scenarios are run against Avalonia, WPF and an Electron app, and published, because measured comparisons are the main argument for adopting Gooey.
- A new built-in Component is not finished until it has a scenario benchmark if it can appear many times on screen.
