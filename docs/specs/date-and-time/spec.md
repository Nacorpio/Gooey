# Date and time: Calendar, pickers, durations and Relative Time

Status: ready-for-agent

Grilled with the author on 2026-11-28 in two rounds; every recommendation was accepted. This is category 8 of the Component categories listed in the components spec's Further Notes. It builds on the components spec (Wave 1 and Wave 3), the core framework spec (Signals, Commands, the Animation Clock, Automation), the advanced-inputs spec (the segmented input Behavior), the forms-and-flows spec (Fields and Validators) and the data-views spec (cell editors).

## Problem Statement

Almost every app shows or asks for dates and times: a due date in a form, a filter for "last 7 days", a time slot, a timestamp on a chat message. Gooey has nothing for any of them. Each app would build its own calendar grid and get the hard parts wrong: the first day of the week in other cultures, non-Gregorian calendars, daylight-saving gaps, typed entry in the right segment order, keyboard navigation, and screen reader support. Timestamps such as "5 min ago" are worse: .NET cannot format them in other languages, and a naive implementation ticks every second for every visible timestamp, which costs frames on a dense screen.

## Solution

Seven Components in `Gooey.Components`:

- **Calendar**: a month grid with year and decade views, selection, blocked dates and day decorations.
- **Date Picker**: a segmented date field with a Calendar in a Popover.
- **Time Picker**: a segmented time field with a list of times in a Popover.
- **Date Time Picker**: a Date Picker and a Time Picker as one value, with an optional time zone.
- **Date Range Picker**: two months side by side, a hover preview of the range, and presets.
- **Duration Box**: a field that takes input such as `1h 30m` and shows it in the culture's format.
- **Relative Time**: text such as "5 min ago" that updates itself at the next unit boundary.

"Now" comes from a `TimeProvider` in the Environment, so apps and tests control time through a public seam. Relative-time strings come from CLDR data compiled into an asset that loads on first use.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. Calendar and Relative Time | components Wave 1, core M2 (Animation Clock) | Calendar, the CLDR relative-time asset, Relative Time |
| 2. Pickers | Stage 1, advanced-inputs Stage 2 (segmented input), components Wave 3 (Popover) | Date Picker, Time Picker, Date Time Picker, the Date Parser Strategy, Validators, Data Grid editors |
| 3. Ranges and durations | Stage 2 | Date Range Picker, Duration Box |

Tickets are written for Stage 1 only.

## User Stories

### Calendar

1. As a user, I want a month grid with today marked and my selection highlighted, so that I pick a date at a glance.
2. As a keyboard user, I want arrow keys to move by day, Page Up and Page Down by month, Shift with Page Up or Page Down by year, and Home and End to the start and end of the week, so that I never need a mouse.
3. As a user, I want to click the header to zoom out to a year and a decade, so that I reach a distant date quickly.
4. As a user, I want the month to slide when it changes, and not with reduced motion, so that I see which way I moved.
5. As an app developer, I want to set a minimum date, a maximum date and a predicate for blocked dates, so that users cannot pick dates my app does not allow.
6. As an app developer, I want a Slot on each day for dots and badges, so that I can mark days with events.
7. As an app developer, I want several months side by side, so that a booking screen shows more at once.
8. As a user, I want the first day of the week, month names and digits from my culture, so that the Calendar reads naturally.
9. As a user of the Hijri, Japanese, Hebrew, Persian or Thai calendar, I want the Calendar in my calendar system, so that dates match the ones I use.
10. As a user, I want ISO week numbers when the app turns them on, so that I can plan by week.
11. As a right-to-left user, I want the Calendar mirrored, so that it reads in my direction.

### Pickers

12. As a user, I want to type a date into segments in my culture's order, step a segment with the arrow keys and paste a formatted date, so that typing is as fast as picking.
13. As an app developer, I want to plug in a parser for input such as "next fri", so that my users can type dates in words.
14. As a user, I want a Time Picker with a list of times at a fixed step, and my culture's 12- or 24-hour clock, so that I pick a time in one click.
15. As an app developer, I want a Date Time Picker that returns a `DateTimeOffset` and can show the time zone, so that scheduled times are unambiguous.
16. As an app developer, I want each picker to work as a Field with Validators for minimum, maximum and blocked dates, so that errors show like any other Field error.
17. As a Data Grid user, I want to edit a date or time cell with the matching picker, so that editing is consistent.

### Ranges and durations

18. As a user, I want to pick a start and an end across two months, with the range previewed as I hover, so that I see the range before I commit.
19. As a user, I want presets such as "Last 7 days" and "This month", so that common ranges take one click.
20. As an app developer, I want a minimum and maximum range length, so that users cannot pick ranges my app cannot handle.
21. As a user, I want to type a duration such as `1h 30m`, so that I enter it the way I say it.

### Relative Time

22. As a chat app user, I want timestamps such as "just now", "5 min ago" and "yesterday" that update by themselves, so that I see how recent a message is.
23. As a user who does not speak English, I want relative times in my language with correct plurals, so that they read naturally.
24. As a user, I want older timestamps shown as dates and the exact time in a Tooltip, so that I can still tell exactly when something happened.
25. As a screen reader user, I want the full absolute date read, so that I do not hear a vague "5 min ago" out of context.

### Agents, contributors and performance

26. As an Agent author, I want to read and set every date and time value as an ISO 8601 string through Automation, so that my Agent does not parse culture formats.
27. As a contributor, I want a fake `TimeProvider` and the Animation Clock stepped by hand, so that tests of "today" and Relative Time are deterministic.
28. As a contributor, I want golden images of each calendar system and culture, so that the Calendar stays correct and polished worldwide.
29. As an app developer, I want 100,000 Relative Time cells in a Data Grid to cost one wake-up per minute boundary and nothing per frame, so that timestamps never slow a dense screen.

## Implementation Decisions

### Package and value types

- All seven Components live in `Gooey.Components`; no new package.
- Values use `DateOnly`, `TimeOnly`, `DateTimeOffset` and `TimeSpan`. `DateTime` is not used, because its `Kind` is ambiguous.
- Ranges are a `DateRange` record struct with inclusive start and end.
- Time zones come from `TimeZoneInfo`; the Date Time Picker shows the zone only when the app opts in.
- No NodaTime dependency. Calendar systems come from the .NET `Calendar` classes behind a public Strategy, so an Extension can add one.

### Time source

- "Today" and Relative Time read from a `TimeProvider` held in the Environment. The default is `TimeProvider.System`.
- Tests and apps replace it through the Environment; there is no other way to set the time.

### Calendar

- A paged month grid. The header zooms out to a year view and then a decade view.
- Keyboard: arrow keys by day, Page Up and Page Down by month, Shift with Page Up or Page Down by year, Home and End to the start and end of the week, Enter or Space to select.
- Minimum and maximum dates and a blocked-date predicate. Blocked days are focusable, announced as unavailable and cannot be selected.
- A per-day Slot for decorations such as dots and badges.
- A month count property shows several months side by side.
- The first day of the week, month and day names and digits come from the culture. ISO week numbers are optional.
- The month change slides with a Motion Token, and not with reduced motion.
- Paged only; a continuous scroll mode can be added later if needed.
- Commands: `calendar.today`, `calendar.next` and `calendar.previous`.

### Pickers (Stage 2)

- The field of each picker uses the segmented input Behavior of the advanced-inputs spec (`docs/specs/advanced-inputs/spec.md`), with segments in the culture's order. Arrow keys step a segment, and a pasted formatted value fills every segment.
- Free-text parsing such as "next fri" goes through a public Date Parser Strategy. None is built in.
- The Date Picker opens a Calendar in a Popover.
- The Time Picker opens a list of times at a step Token (15 minutes by default). Seconds are optional. The clock is 12- or 24-hour from the culture.
- Each picker has a pick API that returns `ValueTask<T?>`, following `emoji.pick`.
- Each picker works as a Field (`docs/specs/forms-and-flows/spec.md`). Built-in Validators: minimum, maximum and blocked dates.
- The Data Grid (`docs/specs/data-views/spec.md`) registers the Date Picker as the editor for `DateOnly` columns, the Time Picker for `TimeOnly` columns, and the Date Time Picker for `DateTimeOffset` columns.

### Ranges and durations (Stage 3)

- The Date Range Picker shows two months side by side and previews the range on hover.
- Presets such as "Last 7 days" are data in a presets Slot.
- Minimum and maximum range length, with a Validator for each.
- The Duration Box accepts input such as `1h 30m` and shows it in the culture's format.

### Relative Time

- CLDR relative-time patterns and plural rules are compiled at build time into one asset, pinned to one CLDR version, and loaded the first time Relative Time needs them.
- Unit thresholds are Tokens (for example, minutes from 45 seconds). Past a cutoff Token (7 days by default), Relative Time shows an absolute date.
- A Tooltip shows the absolute time. The Automation name is always the full absolute date and time.
- Relative Time does not tick. It schedules a wake-up on the Animation Clock at the next unit boundary (minute, hour, day). All visible Relative Time Elements share one wake-up per boundary, and only the Elements whose text changes redraw.
- Relative Time is available as a Data Grid cell template, and the Chat List (`docs/specs/chat-list/spec.md`) uses it for timestamps.

### Tokens

- Cell size, the ring around today, the selected fill, the range band and the month slide Motion are Tokens. All of them follow Density and UI Scale.

### Automation

- The Calendar uses the roles `grid` and `gridcell`. Selected, today and blocked states are announced.
- Values cross Automation as ISO 8601: `2026-11-28`, `14:30`, `2026-11-28T14:30+01:00`, and `PT1H30M` for durations. The display text follows the culture.
- Agents set values with ISO strings, and the same Validators run. ISO 8601 is part of the public contract (ADR-0023).

### Glossary

- `CONTEXT.md` gains a Date and time section with Calendar, Date Picker, Time Picker, Date Time Picker, Date Range Picker, Duration Box, Relative Time and Date Parser.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: drawn pixels, selected values, Automation values, Commands, wake-ups and allocations.
- **The headless window in `Gooey.Testing`** with the recording backend is the main seam.
- **A fake `TimeProvider`**, supplied through the Environment, sets "now"; the Animation Clock is stepped by hand.
- **Unit tests** cover leap days, daylight-saving gaps and overlaps, year boundaries, ISO week 53, and CLDR plurals for Polish, Arabic and Russian.
- **Golden images** (WARP) of each calendar system, the first day of the week in several cultures, right-to-left, light, dark and high contrast, and each Density.
- **Automation Tree assertions** for roles, states and ISO 8601 values.
- **Scenarios** (ADR-0012):
  - A Data Grid of 100,000 rows with a Relative Time column, stepped across a minute boundary: exactly one wake-up per boundary, only visible cells redraw, 0 bytes allocated per frame, and p99 frame time under 8 ms.
  - Paging the Calendar quickly through months, at 0 bytes allocated per frame.
- **No test-only hooks.**

## Out of Scope

- A Scheduler with day, week and month event views: `docs/specs/planning-and-scheduling/spec.md`.
- A built-in natural-language date parser: apps plug one in through the Date Parser Strategy.
- Time zone databases beyond `TimeZoneInfo`.
- Recurrence rules (RRULE) and their editors: `docs/specs/planning-and-scheduling/spec.md`, Stage 2.

## Further Notes

- Stage 1 is ticketed under `issues/`; Stages 2 and 3 are ticketed when they become next.
- Chat List timestamps and Data Grid date cells use Relative Time from ticket 06 of this spec.
- Live Values (`docs/specs/monitoring-and-live-status/spec.md`) show their age with Relative Time on a shared clock.
