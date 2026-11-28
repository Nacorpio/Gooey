# 01: One compiled gadget on the desktop

Status: ready-for-agent
Type: task
Blocked by: core-framework 12 (draw a rounded rectangle Element), and core-framework M2 (Components), not yet ticketed

**What to build:** an app shows one of its Components as a gadget: a borderless window on the desktop with per-pixel transparency, which never steals focus and never appears in the task switcher. This creates `Gooey.Gadgets`.

- [ ] Gadget hosting is defined behind the platform interface (ADR-0016), implemented for Windows, so macOS and Linux can be added later without changing gadget code.
- [ ] A gadget window uses a DirectComposition swap chain with premultiplied alpha, so transparent and non-rectangular gadgets blend with the desktop.
- [ ] The window uses `WS_EX_TOOLWINDOW` and `WS_EX_NOACTIVATE`: it does not take focus when clicked unless the gadget asks, and does not appear in Alt+Tab or the taskbar.
- [ ] A compiled gadget is a normal Component, with no gadget-specific base type.
- [ ] An idle gadget presents 0 frames (ADR-0007).
- [ ] A golden image of a transparent gadget is checked through the headless window; one manual check on the desktop is recorded in this file.
