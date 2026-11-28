# 03: Drawer

Status: ready-for-agent
Type: task
Blocked by: components Wave 3 (Overlays), not yet ticketed

**What to build:** a panel slides in from any edge, either modal over the content or inline beside it.

- [ ] Modal mode is an Overlay with a scrim and a focus trap, closed by Esc, a click outside or a swipe on touch.
- [ ] Inline mode pushes the content aside or overlaps it, without a scrim.
- [ ] Any edge; start and end follow right-to-left.
- [ ] Size and Motion are Tokens; the Motion is removed with reduced motion.
- [ ] Tests step the Animation Clock; golden images cover each edge and mode.
