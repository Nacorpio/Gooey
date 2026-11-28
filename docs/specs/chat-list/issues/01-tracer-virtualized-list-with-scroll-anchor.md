# 01: Tracer: a virtualized Chat List held by a Scroll Anchor

Status: ready-for-agent
Type: task
Blocked by: core-framework 04 (Signal Collections), and core-framework M3 (layout, virtualized list), not yet ticketed

**What to build:** an app binds a Signal Collection of plain-text messages to a Chat List, and it scrolls through 100,000 of them with the view held by a Scroll Anchor, so nothing the user is reading ever moves on its own.

- [ ] The Chat List binds to a Signal Collection of the app's records, each with a stable message ID, and reacts to each insert, removal and move on its own.
- [ ] Messages have an estimated height until measured; measured heights are kept in a Fenwick tree.
- [ ] The Scroll Anchor holds a visible message and its offset; after a prepend, a height change, a Density or UI Scale change or a resize, the anchored message stays at the same pixel.
- [ ] Density and UI Scale changes re-measure only the visible messages.
- [ ] The conversation opens at the newest message.
- [ ] Scrolling 100,000 messages allocates 0 bytes per frame.
- [ ] Tests use a headless window, the recording backend and a seeded synthetic message generator, and check the anchor to the pixel.
