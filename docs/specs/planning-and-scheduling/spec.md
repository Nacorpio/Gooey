# Planning and scheduling: the Time Axis, the Scheduler, recurrence and the Gantt Chart

Status: ready-for-agent

Grilled with the author on 2026-11-28 in two rounds; every recommendation was accepted. This is category 22 of the Component categories in the components spec's Further Notes. It takes over the Scheduler and recurrence rules that the date-and-time spec left out, and defines a shared Time Axis that the agents Run Timeline, the Status History Bar and, later, the Keyframe Timeline build on. It builds on the date-and-time spec (Calendar, culture and calendar systems, `TimeZoneInfo`), the viewers-and-canvas spec (Pan and Zoom, Undo Stack), the collections-and-boards spec (Drag Session, Move Handler), the data-views spec (Tree Grid) and the monitoring-and-live-status spec (Status Kinds).

## Problem Statement

Calendars, booking systems, shift planners, project tools and production schedules all show events and tasks over time. Users expect to see a day, a week or a month, drag a meeting to a new time, set it to repeat every Tuesday, see it in another time zone, and plan a project as bars with dependencies. Gooey has a Calendar and date pickers but no event views, no recurrence, and no shared way to draw time horizontally, so the agents Run Timeline, the Status History Bar and any Gantt chart would each build their own scale, ticks and zoom, and each would get daylight saving time wrong in its own way.

## Solution

- **Time Axis** in `Gooey.Components`: a shared time-to-pixel scale with culture-aware ticks for every zoom, optional collapsed non-working time, horizontal Pan and Zoom, and virtualized lanes.
- A new **`Gooey.Scheduling`** package:
  - **Scheduler**: Day, Work Week, Week, Month, Agenda and Timeline views over one event model, with drag to create, move and resize, time zones and a public **Schedule Rules** Strategy (`IScheduleRules`).
  - **Recurrence**: an RFC 5545 **Recurrence Rule** engine, a **Recurrence Editor** and iCalendar import and export.
  - **Gantt Chart**: a Tree Grid of tasks beside bars on the Time Axis, with **Task Dependencies** and a public **Schedule Calculator** Strategy (`IScheduleCalculator`).

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. Time Axis and Scheduler basics | viewers-and-canvas Stage 1 (Pan and Zoom, Undo Stack), date-and-time Stage 1, collections-and-boards Stage 1, components Waves 1 to 3 | Time Axis, Schedule Events, `IScheduleRules`, Day, Work Week, Week and Month views, drag to create, move and resize, time zones, keyboard, Commands |
| 2. Recurrence | Stage 1 | RRULE engine, Recurrence Editor, the "This, following or all" edit dialog, iCalendar import and export |
| 3. Agenda and Timeline | Stage 2 | Agenda view, Timeline view with resources as rows |
| 4. Gantt Chart | Stage 1, data-views Tree Grid | Gantt Chart, Task Dependencies, `IScheduleCalculator` with the critical path |

The agents Run Timeline and the Status History Bar move onto the Time Axis in their own specs' tickets.

Tickets are written for Stage 1 only.

## User Stories

### Viewing

1. As a user, I want day, work week, week and month views, so that I see my schedule at the scale I need.
2. As a user, I want overlapping events side by side and all-day events in their own band, so that nothing hides another event.
3. As a user, I want working hours shaded, a line at the current time, and the view to open at my working day, so that I orient myself at a glance.
4. As a user, I want a month cell to show "+3 more" when it is full, so that busy days stay readable.
5. As a user, I want to see my schedule in my zone and a second zone beside it, so that I plan across time zones.
6. As a user, I want days around daylight saving changes to show their real 23 or 25 hours, so that times are never wrong.

### Editing

7. As a user, I want to drag over empty time to create an event, and drag or resize an event to change it, snapping to 15 minutes, so that I plan quickly.
8. As a user, I want a preview while dragging and one undo per change, so that mistakes are cheap.
9. As an app developer, I want to decide which moves are allowed, where they snap and which conflicts to flag, so that bookings follow my rules.
10. As a keyboard user, I want to move through slots, create events and move or resize them with the keyboard, and hear each change, so that I schedule without a pointer.

### Recurrence, agenda and Gantt (Stages 2 to 4)

11. As a user, I want events that repeat, with exceptions, and to choose whether an edit applies to one, the following, or all occurrences, so that recurring meetings work as in other calendars.
12. As a user, I want to import and export `.ics` files, so that my events move between tools.
13. As a user, I want an agenda list and a timeline of rooms, people or machines, so that I see availability across resources.
14. As a project manager, I want tasks as bars with milestones, progress, baselines and dependencies, and dependent tasks to move when I move one, so that I plan projects.
15. As a project manager, I want the critical path highlighted, so that I know which tasks set the end date.

### Shared timeline, Agents, contributors and performance

16. As an app developer, I want one time scale for every timeline in my app, so that zoom, ticks and labels behave the same everywhere.
17. As an Agent author, I want to read the visible events and create or move them through Commands that follow the app's rules, so that my Agent schedules safely.
18. As a contributor, I want layout, time zones and rules tested with scripted events, a fake clock and fake rules, so that behavior is verified without test-only hooks.
19. As a user, I want a week with 2,000 events and a Time Axis spanning 10 years to stay smooth, so that busy schedules never lag.

## Implementation Decisions

### Packages

- `Gooey.Components` holds the Time Axis, because the agents Run Timeline and the Status History Bar need it.
- `Gooey.Scheduling` holds the Scheduler, Schedule Events, `IScheduleRules`, the RRULE engine, the Recurrence Editor, iCalendar import and export, the Gantt Chart and `IScheduleCalculator`. It depends on `Gooey.Components` and the data-views Tree Grid.

### Time Axis

- Maps `DateTimeOffset` to x and back.
- Generates ticks for each zoom level, from minutes to years, with culture-aware labels from the date-and-time spec's culture support.
- Can collapse non-working time, such as nights and weekends.
- Pans and zooms horizontally on Pan and Zoom (`docs/specs/viewers-and-canvas/spec.md`).
- Lanes are virtualized; only visible lanes and visible time are laid out.

### Schedule Events and rules

- Events are an app-owned Signal Collection. A Schedule Event has an id, a title, a start and end as `DateTimeOffset` or an all-day date range, a `TimeZoneInfo` id, a recurrence (from Stage 2), resource ids, and a color or Status Kind.
- `IScheduleRules` is a public Strategy that decides whether a create, move or resize is allowed, where it snaps, and which conflicts to flag. The default allows everything and snaps to 15 minutes.
- Working hours come from a Token or from `IScheduleRules`.

### Views

- **Day, Work Week and Week**: a time grid. Overlapping events form clusters; each event takes the first free column and widens into free columns to its right. All-day and multi-day events sit in a band above the grid. Working hours are shaded, a current-time line ticks on the shared clock, and the view opens scrolled to the working day.
- **Month**: built on the date-and-time Calendar month grid; cells show the events that fit and "+N more", which opens a Popover.
- **Agenda** (Stage 3): a virtualized list of events by day.
- **Timeline** (Stage 3): resources as rows on the Time Axis.
- All views share one event model and one selection; switching views keeps the visible date.

### Editing

- Drag over empty time creates an event; dragging an event moves it, and dragging its edge resizes it. Drags use the Drag Session and the Move Handler (`docs/specs/collections-and-boards/spec.md`).
- The Scheduler shows a preview, checked by `IScheduleRules`, before the app's Move Handler commits it.
- Each change is one Undo Stack entry.

### Time zones

- Events are stored as `DateTimeOffset` plus a `TimeZoneInfo` id; no NodaTime, as in the date-and-time spec.
- The Scheduler shows one display zone and an optional second zone column.
- Days around daylight saving changes show their real length (23 or 25 hours), with skipped and repeated hours drawn correctly.

### Recurrence (Stage 2)

- Gooey's own RFC 5545 engine, with no dependency: FREQ, INTERVAL, COUNT, UNTIL, BYDAY, BYMONTHDAY, BYMONTH and BYSETPOS, plus EXDATE and overridden occurrences.
- Occurrences are expanded lazily for the visible range only.
- Editing a recurring event asks "This event", "This and following events" or "All events".
- The Recurrence Editor builds rules with presets (daily, weekdays, weekly, monthly, yearly) and a custom form, and shows a summary such as "Every Tuesday until 30 June".
- iCalendar (`.ics`) import and export of VEVENTs.

### Gantt Chart (Stage 4)

- A Tree Grid of tasks on the left (`docs/specs/data-views/spec.md`) and bars on the Time Axis on the right, with rows kept in sync.
- Summary bars, milestones, a progress fill and optional baseline bars.
- **Task Dependencies**: finish-to-start, start-to-start, finish-to-finish and start-to-finish, drawn as routed arrows; dragging from one bar to another links them.
- Dragging a bar moves it, and dragging its edge resizes it.
- `IScheduleCalculator` is a public Strategy that moves dependent tasks; the built-in calculator does a forward pass and computes the critical path. No resource leveling.

### Keyboard and accessibility

- Arrow keys move through time slots; Enter on an empty slot creates an event; Tab moves between events in time order.
- With an event selected, Alt+arrows move it by the snap interval and Shift+Alt+arrows resize it.
- Each change is announced, such as "Design review moved to 14:30 to 15:30".
- Automation exposes each event with its title, time range, zone, recurrence summary and resources.

### Commands and Agents

- `schedule.createEvent`, `schedule.moveEvent`, `schedule.resizeEvent`, `schedule.deleteEvent`, `schedule.goToDate` and `schedule.setView`. Each passes through `IScheduleRules`, so an Agent cannot break rules a person could not.
- The app sets each Command's Risk; moving or deleting events with other attendees is recommended as "needs confirmation".
- Agents can read the visible range as JSON.

### Glossary

- `CONTEXT.md` gains a Scheduling section with Time Axis, Scheduler, Schedule Event, Schedule Rules, Recurrence Rule, Recurrence Editor, Gantt Chart, Task Dependency and Schedule Calculator.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: positions on the Time Axis, laid-out events, the Move Handler's preview, the Undo Stack, drawn pixels, Automation values, announcements and allocations.
- **Time Axis tests**: round trips between time and x, ticks at every zoom in several cultures, and collapsed non-working time.
- **Layout tests** with scripted events: overlap clusters and columns, the all-day band, "+N more", and 23- and 25-hour days around daylight saving changes in several zones.
- **Fakes through public Strategies**: `IScheduleRules` that rejects, snaps and flags conflicts, and a fake time source for the current-time line.
- **Scripted Input Events** for drag to create, move and resize, checked against the Move Handler preview and the Undo Stack, and for keyboard moves and announcements.
- **The headless window in `Gooey.Testing`**, with golden images (WARP) of each view at each Density, light, dark, high contrast and right-to-left, and Automation assertions on event names, time ranges and zones.
- **Scenarios** (ADR-0012), each at a p99 frame time under 8 ms and 0 bytes allocated per frame after warm-up:
  - A Week view with 2,000 heavily overlapping events while one is dragged across days.
  - Zooming the Time Axis from years to minutes across 10 years of ticks.
  - Stage 3: a Timeline view with 1,000 resources and 50,000 events, scrolling.
  - Stage 4: a Gantt Chart with 10,000 tasks and 20,000 dependencies, moving a task that reschedules its chain.
- **No test-only hooks.**

## Out of Scope

- Resource leveling and automatic project scheduling beyond the forward pass.
- Calendar server sync (CalDAV, Exchange, Google Calendar): the app's.
- Time zone databases beyond `TimeZoneInfo`.
- Booking and payment flows.

## Further Notes

- Stage 1 is ticketed under `issues/`; later stages are ticketed when they become next.
- `Gooey.Scheduling` is noted in ADR-0021.
- The Keyframe Timeline and the Curve Editor of `docs/specs/creative-and-pro-tool-controls/spec.md` draw time on the Time Axis.
