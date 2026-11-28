# 01: Status registry

Status: ready-for-agent
Type: task
Blocked by: components Wave 1

**What to build:** apps, Extensions and Themes define statuses that are never told apart by color alone.

- [ ] An open registry of Status Kinds in `Gooey.Components`, built on the same registry mechanism as Presence.
- [ ] Built-in ok, info, warning, error, critical, unknown, pending, running, paused and disabled Kinds.
- [ ] A Kind declares a name, a color Token, a shape (glyph or `Path`), Automation text, a severity rank and whether it counts as available.
- [ ] Registering a Kind without a shape, or with the same color and shape as another, is reported.
- [ ] Tests cover registration, the reports and the severity order.
