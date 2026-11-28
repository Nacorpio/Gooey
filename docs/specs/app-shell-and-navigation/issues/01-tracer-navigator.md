# 01: Tracer: the Navigator

Status: ready-for-agent
Type: task
Blocked by: core-framework 06 and 08 (Commands, Key Bindings as data)

**What to build:** an app declares its routes as data and navigates with Commands, with Back and Forward working like a browser.

- [ ] Routes are data; the current route is a Signal.
- [ ] `nav.go(route)`, `nav.back` and `nav.forward` are Commands with a safe Command Risk.
- [ ] Alt+Left, Alt+Right and mouse buttons 4 and 5 are default Key Bindings for Back and Forward.
- [ ] History is a public Strategy; the default keeps a back and a forward stack.
- [ ] Tests navigate through Commands, keys and mouse buttons in a headless window, and replace the history with a fake.
