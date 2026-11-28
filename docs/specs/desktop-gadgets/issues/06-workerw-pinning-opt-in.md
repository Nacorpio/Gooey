# 06: Pinning behind the desktop icons (opt-in)

Status: ready-for-agent
Type: task
Blocked by: 03

**What to build:** a user who wants it can pin a gadget behind the desktop icons, as wallpaper tools do. This uses Explorer's undocumented `WorkerW` window, so it is opt-in and must recover when Explorer restarts.

- [ ] An opt-in mode re-parents a gadget window into Explorer's `WorkerW` window.
- [ ] When Explorer restarts, pinned gadgets are pinned again, or fall back to the bottom mode if pinning fails.
- [ ] The mode is marked as undocumented and unsupported in its API documentation and in the gallery.
- [ ] One manual check, including an Explorer restart, is recorded in this file with the Windows version tested.
