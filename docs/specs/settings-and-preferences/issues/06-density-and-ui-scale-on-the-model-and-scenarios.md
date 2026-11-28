# 06: Density and UI Scale on the settings model, and the Stage 1 Scenarios

Status: ready-for-agent
Type: task
Blocked by: 01 to 04, density 04, and ui-scale tickets, not yet built

**What to build:** Density and UI Scale prove the settings model in real use, and Stage 1 is closed by its Scenarios.

- [ ] The chosen Density and the UI Scale are declared as settings and stored through `ISettingsStore`; their existing behavior does not change.
- [ ] A Scenario (ADR-0012): loading 2,000 settings at startup in under 5 ms.
- [ ] A Scenario: 10,000 writes per second coalesced into at most one file write per 500 ms, at 0 bytes allocated per frame.
