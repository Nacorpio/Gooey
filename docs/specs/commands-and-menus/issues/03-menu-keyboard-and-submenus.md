# 03: Menu keyboard and submenus

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** menus work like native Windows menus from the keyboard, and submenus never close under a moving pointer.

- [ ] Arrows move between items; Right opens a submenu and Left closes it; type-ahead jumps by first letters; Enter or Space runs the item; Esc closes one level.
- [ ] Access keys are underlined while Alt is held and run their item.
- [ ] Check and radio items show and toggle their state.
- [ ] Disabled items stay visible, are skipped by the keyboard, and can show a tooltip with the reason.
- [ ] Submenus open after a hover delay (a Token); a safe triangle keeps a submenu open while the pointer moves toward it.
- [ ] Menus move to a borderless operating-system window when they do not fit (ADR-0022).
- [ ] Tests cover every key, access keys, check and radio items, and pointer paths: a diagonal move toward a submenu keeps it open, a move along the menu switches it.
