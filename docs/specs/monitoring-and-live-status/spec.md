# Monitoring and live status: the Status registry, Status Indicator, Animated Number, Live Value, Status History Bar and Status Board

Status: ready-for-agent

Grilled with the author on 2026-11-28 in two rounds; every recommendation was accepted. This is category 25 of the Component categories in the components spec's Further Notes. It builds on the core framework spec (Signals, Animation Clock, Automation, Reduced Motion), the components spec (Style Variants, Tooltip, Tokens), the identity-and-reactions spec (the open registry of Presence), the date-and-time spec (Relative Time) and the collections-and-boards spec (Item Grid). Sparklines, Gauges, KPI Tiles and Strip Charts belong to category 10 (Charts).

## Problem Statement

Operations consoles, build dashboards, trading screens, device monitors, Agent run views and status pages show many live states and numbers at once. Each app draws its own colored dots, which color-blind users cannot tell apart; numbers jump or jitter as they change; values keep showing long after their source has stopped sending; and a flapping service floods screen readers with announcements. A feed that sends 1,000 updates a second must not cost 1,000 redraws, and a board of thousands of services must roll up to a few groups a person can scan.

## Solution

- An open **Status registry** of **Status Kinds**, like Presence and Densities, each with a color, a shape, Automation text and a severity rank.
- Five Components in `Gooey.Components`:
  - **Status Indicator**: a status shown as a Dot, Icon, Label or Pill.
  - **Animated Number**: a number that counts or rolls to its new value.
  - **Live Value**: a value with its age, which dims when stale.
  - **Status History Bar** (Stage 2): past states per time slot, like an uptime bar.
  - **Status Board** (Stage 2): a dense grid of statuses, grouped and rolled up through a public **Status Rollup** Strategy.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. Status and numbers | components Wave 1, core M2 (Animation Clock), date-and-time ticket 06 (Relative Time) | Status registry, Status Indicator, attention and announcements, Animated Number, Live Value |
| 2. History and boards | Stage 1, components Wave 3 (Tooltip), collections-and-boards Stage 1 (Item Grid) | Status History Bar, Status Board, `IStatusRollup` |
| 3. Adoption | Stage 1 | The Severity Chip, Status Bar items, Tree View rows and the Tool Call Card state move onto the Status Indicator, in their own specs' tickets |

Tickets are written for Stage 1 only.

## User Stories

### Statuses

1. As a color-blind user, I want every status to have its own shape as well as color, so that I can tell them apart.
2. As an app developer, I want to register my own statuses, such as "degraded" or "maintenance", and restyle the built-in ones, so that statuses match my domain and Theme.
3. As an app developer, I want a status as a dot, an icon, a label or a pill, so that it fits a table cell, a tree row or a header.
4. As a screen reader user, I want even a dot to have a name, so that I hear every status.
5. As an operator, I want a critical status to draw my eye without strobing, so that I notice it without discomfort.
6. As a screen reader user, I want worse statuses announced, and a flapping service merged into one announcement, so that I hear what matters without a flood.

### Numbers and values

7. As a user, I want changing numbers to count to their new value without jittering width, so that I follow the change.
8. As a trader, I want a quick flash showing whether a number went up or down, so that I see the direction at a glance.
9. As a user, I want a number updated mid-animation to continue smoothly, so that fast feeds never look jumpy.
10. As an operator, I want to see how old a value is and have it dim when its source stops sending, so that I never trust stale data.
11. As a user with Reduced Motion, I want values to snap instead of animate, so that motion never bothers me.

### History and boards (Stage 2)

12. As an operator, I want a strip of past states per time slot with an uptime percentage, so that I see a service's history at a glance.
13. As an operator, I want to hover or arrow through slots and open the incident behind one, so that I investigate from the strip.
14. As an operator, I want thousands of services in a grid grouped by region, with each group showing its worst status and counts, so that I scan the whole system.
15. As an operations team, I want to replace the roll-up rule, so that one flapping check does not turn a whole region red.

### Agents, contributors and performance

16. As an Agent author, I want statuses as names, values with timestamps and a board as a JSON summary, so that my Agent reasons about system health.
17. As a contributor, I want statuses, animations, staleness and announcements tested with a hand-stepped clock and scripted Signal updates, so that behavior is verified without test-only hooks.
18. As a user, I want 10,000 statuses and 1,000 numbers on a 1,000 Hz feed to stay smooth at 0 bytes allocated per frame, so that dense dashboards never stutter.

## Implementation Decisions

### Package

- Everything lives in `Gooey.Components`; no new package.

### Status registry

- Status Kinds come from an open registry, like Presence and Densities. Built in: ok, info, warning, error, critical, unknown, pending, running, paused and disabled. Apps, Extensions and Themes register their own.
- A Status Kind declares a name (public contract, ADR-0023), a color Token, a shape (an icon glyph or a `Path`), its Automation text, a severity rank, and whether it counts as available.
- Registering a Kind without a shape, or with the same color and shape as another, is reported, so color is never the only signal.
- Presence (`docs/specs/identity-and-reactions/spec.md`) stays a separate registry for people, built on the same registry mechanism.

### Status Indicator

- One Component with a Style Variant per form:
  - **Dot**: the shape only, 8 px at the default Density.
  - **Icon**: the shape at icon size.
  - **Label**: the shape and the Kind's text.
  - **Pill**: a filled chip with the shape and text.
- Every form has the Kind's Automation text as its accessible name.
- A `running` Kind spins; Reduced Motion stops it.
- The Kind is bound to a Signal, so a change redraws only that indicator.

### Attention and announcements

- A critical status may pulse, never more than 3 times a second (WCAG 2.3.1); Reduced Motion turns the pulse off.
- When a status gets worse, a live region announces it: politely for warning, assertively for critical.
- Announcements are throttled, and changes inside a group are merged ("3 services degraded").

### Animated Number

- Counts from the old to the new value on the Animation Clock by default; rolling digits are an option.
- Formatting is culture-aware .NET formatting; tabular figures keep the width steady.
- An update mid-animation retargets it smoothly instead of restarting.
- An optional flash shows the direction of the change, with up and down color Tokens.
- Reduced Motion snaps to the new value. Automation reports only the final value.

### Live Value

- A value with its timestamp. Its age shows through Relative Time (`docs/specs/date-and-time/spec.md`), ticking on a shared clock, not a timer per value.
- Past a stale threshold (a Token), the value dims and shows the `stale` Status; past a second threshold, it shows `unknown`.

### Status History Bar (Stage 2)

- The app supplies samples: a time and a Kind.
- The bar splits its time range into slots that fit its width; each slot shows the roll-up of its samples, the worst Kind by default.
- Hover or focus shows a Tooltip with the slot's time range, Kind and sample count; arrow keys move between slots; activating a slot runs an app Command.
- An optional uptime percentage is computed from the Kinds' "counts as available" flag.

### Status Board (Stage 2)

- Built on the Item Grid (`docs/specs/collections-and-boards/spec.md`): virtualized, with keyboard grid navigation.
- A tile shows a Status Indicator, a name, and optionally a Live Value or Animated Number.
- Collapsible group headers show the rolled-up Kind and counts, such as "2 error, 5 ok".
- Sorting puts the worst first or keeps a fixed order; a filter narrows tiles by Kind.
- The roll-up rule is a public `IStatusRollup` Strategy; the default is "worst of".

### Update rate

- Every Component binds to Signals, which keep only the latest value per frame. A source pushing 1,000 updates a second redraws once per frame, and only the Elements that changed. There is no source Strategy; the app's data layer writes the Signals.

### Automation and Agents

- Statuses cross Automation as the Kind's name, never as a color. A Live Value also exposes its timestamp and whether it is stale.
- A Status Board can be read as a JSON summary: groups, roll-ups, and each tile's Kind and age.
- These Components are read-only: they show status and define no Commands of their own.

### Glossary

- `CONTEXT.md` gains a Live status section with Status Kind, Status Indicator, Animated Number, Live Value, Status History Bar, Status Board and Status Rollup.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: registry results and reports, drawn pixels, announcements, Automation values and allocations.
- **Registry tests**: registering Kinds, reports for a missing shape and for a duplicated color and shape, and the severity order.
- **Scripted Signal updates** with the Animation Clock stepped by hand: Animated Number retargeting, Live Value thresholds through a fake time source, and Reduced Motion on and off.
- **Announcement tests**: politeness per Kind, throttling and merging for a flapping service, and a check that pulses never exceed 3 Hz.
- **The headless window in `Gooey.Testing`**, with golden images (WARP) of every form and Kind at each Density, light, dark, high contrast and right-to-left, and Automation assertions on Kind names, timestamps and staleness.
- **Scenarios** (ADR-0012), each at a p99 frame time under 8 ms and 0 bytes allocated per frame after warm-up:
  - 10,000 Status Indicators and 1,000 Animated Numbers updating from a 1,000 Hz feed.
  - 2,000 Live Values whose age ticks every second.
  - Stage 2: a 5,000-tile Status Board with roll-ups recomputed on every change, and 200 Status History Bars of 90 days of one-minute samples.
- **No test-only hooks.**

## Out of Scope

- Sparklines, Gauges, KPI Tiles and Strip Charts: category 10 (Charts).
- Alert rules, thresholds on raw metrics and notification routing: the app's.
- Data sources and collection: the app's data layer writes Signals.

## Further Notes

- Stage 1 is ticketed under `issues/`; Stage 2 is ticketed when it becomes next, and Stage 3 lives in the tickets of the specs that adopt the Status Indicator.
- The Status History Bar draws its slots on the shared Time Axis of `docs/specs/planning-and-scheduling/spec.md`.
