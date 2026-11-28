# 07: Window Commands, the system menu and Automation

Status: ready-for-agent
Type: task
Blocked by: 06, core-framework 06 (Command registry), and core-framework M7 (Automation), not yet ticketed

**What to build:** users, Key Bindings and Agents manage windows through the same Commands, the native system menu works in every mode, and screen readers hear a custom Title Bar as a native one. This ticket closes Stage 1.

- [ ] `window.minimize`, `window.maximize`, `window.restore` and `window.close` are Commands (ADR-0010); `window.close` has a Command Risk that asks first when the app reports unsaved state.
- [ ] Alt+Space and a right-click on a Caption open the native system menu in every Chrome Mode.
- [ ] Alt+F4 runs `window.close`; Win+Up and Win+Down stay with the operating system.
- [ ] The Title Bar has role `titlebar`, and the caption buttons carry the native roles and names Narrator reads on a native window (ADR-0008).
- [ ] Tests cover each Command, the unsaved-state Risk and the Automation Tree.
- [ ] The manual checklist from the spec is run on the reference machine and recorded here.
