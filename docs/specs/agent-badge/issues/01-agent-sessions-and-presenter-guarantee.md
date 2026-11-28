# 01: Agent Sessions and the presenter guarantee

Status: ready-for-agent
Type: task
Blocked by: core-framework M7 (Automation)

**What to build:** Agent Sessions in core automation, and the rule that no Agent acts unseen, proven without any UI through a recording presenter.

- [ ] An Agent Session begins with a name, an optional mission and an optional plan of Agent Steps; a step can name the Command it will invoke.
- [ ] Steps move through to come, running, waiting for confirmation, done, failed and cancelled.
- [ ] The plan can change while running; every revision and every completed step is an audit trail entry.
- [ ] `RunStepAsync` returns a `StepOutcome` (done, failed, denied); denial is not an exception.
- [ ] Stop cancels the session's `CancellationToken`, pending automation calls throw `OperationCanceledException`, and steps to come become cancelled.
- [ ] Pause lets the running step finish and holds the next automation call until Resume.
- [ ] A session can report its cost.
- [ ] `IAgentSessionPresenter` is a public Strategy. Starting an acting session with no presenter fails with an error that names the fix, unless the app explicitly sets Agent presence to hidden; every hidden session is recorded in the audit trail.
- [ ] `Gooey.Testing` registers a recording presenter, and tests through it cover each rule above.
