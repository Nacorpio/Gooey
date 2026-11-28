# 01: Tracer: the Command Item Behavior and a Menu

Status: ready-for-agent
Type: task
Blocked by: core-framework M8 (Overlays), not yet ticketed, and core-framework 06 and 08 (Commands, Key Bindings as data)

**What to build:** an app shows a Menu of Commands, each with its name, icon, shortcut and enabled state from the Command itself, and clicking an item runs it.

- [ ] A public Command Item Behavior presents a Command: display name and icon from its metadata, Key Binding text, enabled state from its can-run Signal, checked state for toggle Commands, and a Command Risk marker.
- [ ] A Menu shows Command items in an Overlay; clicking an enabled item runs its Command and closes the Menu.
- [ ] A change to a Command's can-run Signal updates the open Menu.
- [ ] Apps can apply the Behavior to their own Elements.
- [ ] Tests open a Menu in a headless window, run an item, and check enabled, checked and Risk states.
