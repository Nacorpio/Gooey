# 04: Gate decisions visible in the run views

Status: ready-for-agent
Type: task
Blocked by: 02 (gate Spans in the run model), 03 (engine consultation and low-confidence escalation)

**What to build:** the run views show not just what an Agent did but what it decided and why, so timeline and conversation tell one story.

- [ ] Gate Spans draw as first-class bars on the Run Timeline, visually distinct from model and tool call Spans.
- [ ] A Run detail shows the gate's question and answer beside the Tool Call Card of the action it gated.
- [ ] A Run that escalates repeatedly is flagged in the Run Tree, so a struggling Agent is spotted early.
- [ ] The Agent Badge reflects a Run paused by a low-confidence gate exactly as it reflects any waiting Run.
- [ ] Golden images of gate Spans on the Timeline, a gate decision beside its Tool Call Card, and an escalation in the Approval Inbox, light, dark and high contrast.
