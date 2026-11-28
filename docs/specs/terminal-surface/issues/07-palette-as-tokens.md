# 07: Palette as Tokens

Status: ready-for-agent
Type: task
Blocked by: 01, and core-framework M5 (Tokens and Themes), not yet ticketed

**What to build:** a Theme sets the terminal's palette, so a Terminal Surface matches the rest of the app in light and dark mode (ADR-0014).

- [ ] The 16 base colors, plus the default foreground, background, cursor and selection colors, are Tokens.
- [ ] Changing the Theme or Theme Variant redraws the surface with the new palette without touching cell data.
- [ ] Built-in Themes provide a palette with readable contrast in light and dark mode.
- [ ] Tests switch Themes and check the drawn colors.
