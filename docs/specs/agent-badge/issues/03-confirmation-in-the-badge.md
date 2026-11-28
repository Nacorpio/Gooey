# 03: Confirmation in the badge

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** risky steps wait for the user's confirmation inside the badge, next to the step.

- [ ] A step whose Command Risk is above safe waits for confirmation and expands the badge to it; screen readers announce it.
- [ ] Approve runs the step, Deny returns `StepOutcome.Denied`, and Approve for this session stops asking for the same Command in this session.
- [ ] Approve for this session is never offered for a destructive Command, which asks every time.
- [ ] A waiting step has no timeout, and the Agent can cancel it.
- [ ] The confirmation hook of ai-providers 06 and system-one's safety gate both lead to this confirmation.
- [ ] Confirmation works from the keyboard only.
