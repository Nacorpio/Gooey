# 06: The Title Bar Component

Status: ready-for-agent
Type: task
Blocked by: 03, and components Wave 1

**What to build:** a polished Title Bar Component that apps fill with tabs, search or menus, and that a Theme restyles as data (ADR-0014, ADR-0015).

- [ ] Parts: Root, Icon, Title and the caption buttons. Slots: Leading, Center and Trailing. By default the icon and title sit in Leading and the caption buttons at the end.
- [ ] The title's alignment and the Center Slot's alignment are Style properties settable as Tokens: Start, Center in the window, Center in the remaining space, End. Defaults: Start for the title, Center in the window for the Center Slot.
- [ ] Height is a Token, 32 device-independent pixels by default, and follows Density.
- [ ] It has an `inactive` state, follows the accent-color-on-title-bars setting when the Theme allows, and stays transparent where Mica is on.
- [ ] It works in Extended mode (room for DWM buttons) and Custom mode (its own buttons), and an app can replace it with its own Component that assigns Chrome Roles.
- [ ] Golden images cover each Chrome Mode, active and inactive, maximized, right-to-left, each alignment and Slot content.
