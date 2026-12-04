# 06: Gated-loop scenario and Automation supervision

Status: ready-for-agent
Type: task
Blocked by: 04 (gate decisions visible in the run views), 05 (System One implementation and privacy rules)

**What to build:** the closing verification: gating holds up at scale and is supervisable by Agents and readable by screen readers.

- [ ] A gated agent loop of 10,000 steps with a gate call per step runs at 0 bytes allocated per frame while idle and a p99 frame time under 8 ms.
- [ ] 1,000 concurrent gated Runs feed the Run Timeline without dropping frames.
- [ ] Automation Tree assertions: gate Spans expose their roles, states, question and answer; an orchestrating Agent can read its sub-Agents' gate decisions.
- [ ] The rule that an Agent cannot answer a gate escalation is asserted through Automation.
- [ ] The scenario runs in CI alongside the agents spec's scenarios.
