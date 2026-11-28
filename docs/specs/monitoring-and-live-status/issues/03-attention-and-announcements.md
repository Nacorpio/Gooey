# 03: Attention and announcements

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** bad news draws attention without strobing and without flooding screen readers.

- [ ] A critical status may pulse at no more than 3 times a second; Reduced Motion turns the pulse off.
- [ ] A worse status is announced through a live region: politely for warning, assertively for critical.
- [ ] Announcements are throttled, and changes within a group are merged ("3 services degraded").
- [ ] Tests flap a status with scripted Signal updates and assert on the announcements and the pulse rate.
