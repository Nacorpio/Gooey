# 04: Culture, calendar systems, week numbers and right-to-left

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** the Calendar reads naturally in any culture and calendar system.

- [ ] The first day of the week, month and day names and digits come from the culture.
- [ ] Calendar systems come from the .NET `Calendar` classes behind a public Strategy: Gregorian by default, plus Hijri, Japanese, Hebrew, Persian and Thai.
- [ ] Optional ISO week numbers in a leading column.
- [ ] The Calendar mirrors in right-to-left.
- [ ] Unit tests cover leap days, year boundaries and ISO week 53; golden images cover each calendar system, several first days of the week, and right-to-left.
