# 03: Adaptive Navigation View

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** on narrow windows the sidebar gives its space to the content, first as an icon rail, then as an overlay.

- [ ] At width thresholds set by Tokens, the Navigation View collapses to an icon rail, then to an overlay opened by a menu button.
- [ ] In the icon rail, labels show as Tooltips once components Wave 3 exists, and in the Automation Tree always.
- [ ] Opening the overlay moves focus into it; closing it with Esc, a selection or a click outside returns focus.
- [ ] Tests drive width changes in a headless window and check each mode and the focus handling.
