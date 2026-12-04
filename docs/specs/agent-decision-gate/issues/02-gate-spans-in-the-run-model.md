# 02: Gate Spans in the run model

Status: ready-for-agent
Type: task
Blocked by: 01 (gate Strategy and the no-op gate), and the agents spec ticket 01 (run model and run source)

**What to build:** every consultation of a registered gate is recorded in the run model, so an Agent author can read back what was decided, with what confidence, and why.

- [ ] A gate Span kind registers in the open Span registry with a name, an icon, a color Token and Automation text.
- [ ] Every gate call becomes a Span carrying the decision point, the question, the answer and the confidence.
- [ ] Gate outcomes aggregate per Run (gated, escalated, overrode counts) and roll up to ancestor Runs like tokens and cost.
- [ ] Applying a gate event allocates nothing after warm-up, matching the run model's struct-of-array rules.
- [ ] Scripting a gated Run through the fake gate and reading the Spans back through the run model reproduces the exact decision sequence.
