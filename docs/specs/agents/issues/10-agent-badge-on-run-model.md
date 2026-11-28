# 10: Agent Badge on the run model

Status: ready-for-agent
Type: task
Blocked by: 09, and the agent-badge tickets

**What to build:** the Agent Badge reads the same run model as the orchestration views, and approvals are shared.

- [ ] An Agent Session is an Agent Run whose Agent operates the UI; the Badge reads it from the run model without changing its behavior.
- [ ] An approval answered in the Badge disappears from the Approval Inbox, and the other way round.
- [ ] Agent Session confirmations keep the Badge's rule of no timeout.
