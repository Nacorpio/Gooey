# 03: Day, Work Week and Week views

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** a time grid where overlapping events never hide each other.

- [ ] Overlapping events form clusters; each takes the first free column and widens into free columns to its right.
- [ ] All-day and multi-day events sit in a band above the grid.
- [ ] Working hours are shaded; a current-time line ticks on the shared clock; the view opens scrolled to the working day.
- [ ] Layout tests with scripted events cover clusters, columns and the all-day band; a fake time source drives the current-time line.
