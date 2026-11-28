# 04: App-wide scale, per-user storage and the announcement

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** the UI Scale applies to every window of the app, survives a restart, can be overridden for one window, and is announced when it changes.

- [ ] UI Scale is set for the whole app through the Environment and applies to every window, including windows opened later.
- [ ] A per-window API overrides the app-wide scale; the Commands change a window's own scale only when it has one, and the app-wide scale otherwise.
- [ ] The app-wide scale is stored per user through the replaceable settings store that Density uses (density 04), and restored before the first window is shown.
- [ ] A stored value outside the range of the steps is clamped and reported.
- [ ] After a change, the Automation Tree raises an announcement with the new value (ADR-0008).
- [ ] Tests use a fake settings store through its public Strategy, restart with a stored scale, open a second window, override one window, and check the announcement.
