# 03: Default Key Bindings for UI Scale

Status: ready-for-agent
Type: task
Blocked by: 02, and core-framework 08 (Key Bindings as data)

**What to build:** Ctrl and +, Ctrl and - and Ctrl+0 zoom the app out of the box, as ordinary Key Bindings an app can rebind or remove.

- [ ] Default Key Bindings, stored as data: Ctrl and +, Ctrl+= and numpad + to `view.scale.increase`; Ctrl and - and numpad - to `view.scale.decrease`; Ctrl+0 and numpad 0 to `view.scale.reset`.
- [ ] An app can rebind or remove each default, and a clash with an app's own binding is reported as a conflict.
- [ ] Ctrl + mouse wheel changes the scale only when the app opts in, and a Component that handles Ctrl + wheel itself receives it first.
- [ ] Tests send each chord through the Key Binding resolver in a headless window, and check the opt-in and a Component that handles the wheel.
