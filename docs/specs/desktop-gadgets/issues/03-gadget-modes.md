# 03: Gadget modes

Status: ready-for-agent
Type: task
Blocked by: 01, core-framework 08 (Key Bindings as data), and core-framework 52 (Key Bindings invoke Commands)

**What to build:** each gadget sits on the desktop below other windows, stays on top of them, or lets clicks pass through, and the user can bring all gadgets to the front with one key.

- [ ] Modes per gadget: on the desktop (bottom of the z-order), always on top, and click-through (`WS_EX_TRANSPARENT`).
- [ ] Changing a gadget's mode takes effect at once and is remembered.
- [ ] A Command brings all gadgets to the front, with a default Key Binding, so Agents can use it too.
- [ ] Tests change modes through the platform service and check the window styles.
