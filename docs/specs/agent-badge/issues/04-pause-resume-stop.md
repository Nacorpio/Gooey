# 04: Pause, Resume and Stop

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** the user can pause, resume and stop an Agent from the badge, the keyboard, or by acting themselves.

- [ ] `agent.pause`, `agent.resume` and `agent.stop` are Commands, offered as buttons in the expanded badge.
- [ ] Stop has a default Key Binding, Shift+Esc, which users can change.
- [ ] A replaceable Strategy decides which user input pauses an Agent; by default typing, invoking a Command and changing a value pause it, and scrolling, hovering and focusing do not.
- [ ] A paused badge offers Resume and shows the paused state in the Automation Tree.
- [ ] `docs/humans/08-automation-and-agents.md` describes Pause, Stop and confirmation.
