# 03: Engine consultation and low-confidence escalation

Status: ready-for-agent
Type: task
Blocked by: 02 (gate Spans in the run model)

**What to build:** an orchestration engine that opts in by registering a gate has every decision point consulted, and uncertainty flows into the approval machinery that already exists instead of guessing.

- [ ] Registering a gate against a Run Source consults before-action, after-action, terminate, recover, yield and destructive-confirm at the right moments; an ungated Run behaves exactly as today.
- [ ] A below-threshold answer moves the Run to the waiting state with reason "confirmation" and raises an item in the Approval Inbox showing the action, its Command Risk and the gate's confidence.
- [ ] Confidence thresholds are configurable per decision point and scale with Command Risk: destructive-confirm defaults much stricter than before-action.
- [ ] Recovery routing offers the engine retry, re-locate, fall back and escalate; repeated failures escalate to the user rather than retry forever.
- [ ] The gate advises and the engine acts: the gate never invokes Commands itself.
- [ ] Only the user answers a gate escalation; an answer through Automation from an Agent is refused.
- [ ] Demoable end to end with the fake gate: confident answers run, borderline ones pause and ask, refusals stop.
