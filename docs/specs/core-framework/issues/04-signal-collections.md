# 04: Signal Collections report each change

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** an app holds a list in a Signal Collection, and subscribers receive each insert, removal and move as its own change, so a virtualized Chat List later updates only the items that changed instead of scanning the whole list (ADR-0017).

- [ ] Inserting, removing, moving and replacing items reports one change each, with the affected index.
- [ ] Batched edits report their changes in order.
- [ ] Writes from other threads follow the same queueing rule as ticket 03.
- [ ] Reporting a change allocates 0 bytes in steady state.
- [ ] Tests cover each kind of change and a batch that mixes them.
