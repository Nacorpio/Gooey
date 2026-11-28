# 05: The grouping Strategy

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** consecutive messages from one author are grouped, days are separated, and a "New messages" line marks where the user left off, all through a Strategy apps can replace.

- [ ] A grouping Strategy decides author groups (same author within 5 minutes by default, a Token), day separators and the "New messages" line at the first unread message.
- [ ] Separators and the line are rows in the virtualized list, not decorations on messages.
- [ ] Inserting, removing or editing a message updates only the groups it touches.
- [ ] Apps can replace the Strategy, for example to group by thread.
- [ ] Tests cover group boundaries, midnight, the unread line and a replaced Strategy.
