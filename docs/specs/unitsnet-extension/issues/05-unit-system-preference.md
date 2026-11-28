# Add a user preference for the unit system

Status: needs-triage
Type: task

Quantity Components show values in the user's preferred unit system. That preference is a user setting, not a Theme Token: it describes the user, not the app's look.

## What is needed

A user preference for the unit system (metric, imperial, or a per-quantity choice), read from the operating system's region settings by default, that the app and Extensions can read and that the user can change.

## Open questions

- Is this a general "regional preferences" setting (unit system, first day of week, number format) or only units?
- Where do user preferences live in Gooey in general? No ADR covers this yet.

## Done when

- The preference defaults to the operating system's setting on each supported platform.
- Changing it updates every Quantity Component that shows a value, without restarting the app.
