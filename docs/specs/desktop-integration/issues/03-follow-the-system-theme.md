# 03: Follow the system theme

Status: ready-for-agent
Type: task
Blocked by: core-framework M5 (Tokens and Themes), not yet ticketed

**What to build:** a Gooey app follows the user's Windows settings for light and dark mode, accent color, high contrast and text scaling, and updates live when they change, so it looks native without app code (ADR-0014).

- [ ] The system's light or dark mode selects the Theme Variant, and changes while the app runs switch it without a restart.
- [ ] The accent color, high-contrast mode and text scaling feed Tokens, so Themes can use them.
- [ ] The title bar follows dark mode through `DwmSetWindowAttribute`, falling back gracefully on Windows 10 (ADR-0016).
- [ ] An app can opt out and pin its own Theme Variant.
- [ ] Settings are read on change notifications, never per frame.
- [ ] Tests simulate each setting change through the platform service and check the resulting Theme Variant and Tokens.
