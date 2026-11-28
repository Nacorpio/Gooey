# 02: Schedule Events and Schedule Rules

Status: ready-for-agent
Type: task
Blocked by: components Wave 1

**What to build:** the event model and the rules that decide which changes are allowed.

- [ ] `Gooey.Scheduling` holds Schedule Events: id, title, `DateTimeOffset` start and end or an all-day range, a `TimeZoneInfo` id, resource ids, and a color or Status Kind; events are an app-owned Signal Collection.
- [ ] `IScheduleRules` decides whether a create, move or resize is allowed, where it snaps, and which conflicts to flag; the default allows everything and snaps to 15 minutes.
- [ ] Working hours come from a Token or from `IScheduleRules`.
- [ ] Tests use a fake `IScheduleRules` that rejects, snaps and flags conflicts.
