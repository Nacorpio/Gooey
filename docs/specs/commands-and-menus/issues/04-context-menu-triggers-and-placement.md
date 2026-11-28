# 04: Context Menu triggers and placement

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** a Context Menu opens the way Windows opens one, from every kind of input, and always stays on screen.

- [ ] Opens on right mouse up, as `WM_CONTEXTMENU` does.
- [ ] Opens on the Menu key and Shift+F10, anchored to the focused Element.
- [ ] Opens on a long press for touch and pen.
- [ ] Opens at the pointer or anchor, flips at screen edges, and moves to a borderless operating-system window when it does not fit (ADR-0022).
- [ ] Tests send each trigger through the platform service in a headless window and check the position, including near each edge.
