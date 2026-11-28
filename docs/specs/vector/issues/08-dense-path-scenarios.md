# 08: Dense path Scenarios

Status: ready-for-agent
Type: task
Blocked by: 07, and Scenario budgets in CI (ADR-0012, core-framework)

**What to build:** Scenarios that keep the probe's targets true in CI as the renderer grows.

- [ ] A Scenario draws 2,000 path icons of 24 px, and another animates 200 changing paths.
- [ ] Both run at 0 bytes allocated per frame, and get frame-time baselines under ADR-0012.
- [ ] The static Scenario's GPU time is compared with the same icons drawn as glyphs, as in the probe.
