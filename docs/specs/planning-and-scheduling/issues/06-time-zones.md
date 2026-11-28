# 06: Time zones

Status: ready-for-agent
Type: task
Blocked by: 03

**What to build:** schedules that are right in every zone and on daylight saving days.

- [ ] One display zone and an optional second zone column.
- [ ] Days around daylight saving changes show their real length, with skipped and repeated hours drawn correctly.
- [ ] Events keep their own `TimeZoneInfo` id and show correctly in any display zone.
- [ ] Layout tests cover 23- and 25-hour days in several zones.
