# 07: Automation, Command Risk and golden images

Status: ready-for-agent
Type: task
Blocked by: 03, and core-framework M7 (Automation), not yet ticketed

**What to build:** menus sound native to screen readers, risky Commands are marked, and every menu state is pinned by golden images.

- [ ] Roles `menu`, `menuitem`, `menuitemcheckbox`, `menuitemradio` and `menubar`, with names, check states and access keys (ADR-0008).
- [ ] Risky Commands show the Risk marker, and running one from a menu confirms as Command Risk requires (ADR-0010).
- [ ] Golden images (WARP) of menus and the Menu Bar in each state, check and radio items, disabled items, access-key underlines, each Density, right-to-left, light, dark and high contrast.
- [ ] Tests assert on the Automation Tree and the Risk confirmation.
