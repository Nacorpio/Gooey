# 06: Animated Density change

Status: ready-for-agent
Type: task
Blocked by: 01, and core-framework M6 (Animation), not yet ticketed

**What to build:** when Density changes, spacing moves smoothly to its new values instead of jumping, unless the user has asked for reduced motion (ADR-0009).

- [ ] A Density change can animate spacing and sizes with a Transition whose duration and easing are Motion Tokens.
- [ ] Animation is optional per app, and skipped with the operating system's reduce-motion setting.
- [ ] Changing Density again mid-animation continues from the current values.
- [ ] Tests step the Animation Clock through a change and check intermediate layouts.
