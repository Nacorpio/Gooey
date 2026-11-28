# 07: Keyboard, announcements, Commands and Automation

Status: ready-for-agent
Type: task
Blocked by: 05

**What to build:** the Scheduler works without a pointer and for Agents, within the app's rules.

- [ ] Arrow keys move through slots; Enter on an empty slot creates an event; Tab moves between events in time order; Alt+arrows move and Shift+Alt+arrows resize by the snap interval.
- [ ] Each change is announced, such as "Design review moved to 14:30 to 15:30".
- [ ] `schedule.createEvent`, `schedule.moveEvent`, `schedule.resizeEvent`, `schedule.deleteEvent`, `schedule.goToDate` and `schedule.setView` are Commands that pass through `IScheduleRules`.
- [ ] Automation exposes each event's title, time range, zone and resources; Agents can read the visible range as JSON.
