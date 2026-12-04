# 05: System One (Jev) implementation and privacy rules

Status: ready-for-agent
Type: task
Blocked by: 03 (engine consultation and low-confidence escalation)

**What to build:** the System One client from the system-one spec implements the gate Strategy, so per-step gating costs a fraction of a cent and obeys the privacy rules.

- [ ] Noul questions drive the before-action, after-action, terminate, yield and destructive-confirm gates; a choice question drives recovery routing; one call batches the step's questions.
- [ ] The state sent is the Automation Snapshot plus goal and action, within the implementation's state budget.
- [ ] Offline or unreachable service degrades to "no gate": the Run proceeds ungated and the app still works.
- [ ] Sending snapshots or screenshots is opt-in per app and visible to the user.
- [ ] Gate questions and answers are excluded from telemetry message text, per the observability rules.
- [ ] Keys never ship in apps: a distributed app routes through its own backend, and a direct key comes from the credential store in development.
- [ ] Demoable against a recorded System One response, with no live key in CI.
