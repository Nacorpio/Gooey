# 01: Calendar month grid tracer

Status: ready-for-agent
Type: task
Blocked by: components Wave 1, and core-framework 17 (the Environment) and 21 (Animation Clock wake-ups)

**What to build:** an app shows a Calendar, and a user selects a date with the mouse or the keyboard.

- [ ] A paged month grid with day names, today marked and the selected date highlighted; the value is a `DateOnly?` bound to a Signal.
- [ ] "Today" comes from the `TimeProvider` in the Environment; the default is `TimeProvider.System`.
- [ ] Keyboard: arrow keys by day, Page Up and Page Down by month, Shift with Page Up or Page Down by year, Home and End to the start and end of the week, Enter or Space to select. Focus moves across month boundaries.
- [ ] Commands `calendar.today`, `calendar.next` and `calendar.previous`.
- [ ] Cell size, the ring around today and the selected fill are Tokens, and follow Density and UI Scale.
- [ ] Tests use a fake `TimeProvider` through the Environment; golden images cover a month with today and a selection.
