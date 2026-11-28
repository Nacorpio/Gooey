# 09: Links as Commands, raw HTML as text

Status: ready-for-agent
Type: task
Blocked by: 05, core-framework 06 (Command registry), and core-framework M4 (input), not yet ticketed

**What to build:** clicking a link in Markdown runs the `link.open` Command, so the app decides what opening means, and raw HTML in Markdown is shown as text instead of being rendered.

- [ ] Links are underlined on hover, show their target, and invoke `link.open` with the URL when clicked or activated from the keyboard (ADR-0010).
- [ ] The app supplies the `link.open` handler; the default opens http and https URLs in the system browser and refuses other schemes.
- [ ] Raw HTML blocks and inline HTML are shown as text by default; an app can opt in to a replaceable HTML renderer.
- [ ] Tests click and activate links through the headless window and check the invoked Command.
