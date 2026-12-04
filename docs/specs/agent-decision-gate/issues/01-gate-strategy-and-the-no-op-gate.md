# 01: Gate Strategy and the no-op gate

Status: ready-for-agent
Type: task
Blocked by: None (can start immediately)

**What to build:** an app developer registers a decision gate as one public Strategy and receives typed, scored answers to agent decisions as Signals, without any UI or provider involved yet.

- [ ] `IAgentDecisionGate` is a public Strategy in `Gooey.Agents` with one method per decision point: before-action, after-action, terminate, recover, yield, destructive-confirm.
- [ ] Each method takes a compact state (goal, proposed or completed action, last outcome) and returns a typed answer with a confidence.
- [ ] The Strategy declares which decision points it supports as a capability set; an engine never consults an unsupported point.
- [ ] Answers arrive as Signals: the call runs off the UI thread and the answer applies at the next frame.
- [ ] A no-op gate implementation answers "proceed" everywhere, so an app can wire gating before choosing a real decision service.
- [ ] A fake gate in tests plays scripted answers (confident, borderline, refusing, offline) through the public Strategy.
- [ ] The core stays free of AI concepts: the Strategy's types describe decisions, not models.
