# 04: Drag, snap and positions

Status: ready-for-agent
Type: task
Blocked by: 02, core-framework M4 (input), not yet ticketed, and desktop-integration 04 (per-monitor DPI)

**What to build:** the user drags gadgets around the desktop, they snap neatly to screen edges and to each other, and they come back in the same place after a restart or a monitor change.

- [ ] Gadgets can be dragged, and snap to screen edges and to other gadgets within a set distance.
- [ ] Positions are stored per monitor and restored at startup.
- [ ] When a monitor is removed or its DPI changes, gadgets move to a visible position and keep their size in device-independent units.
- [ ] Tests cover snapping, restoring, and a removed monitor through the platform service.
