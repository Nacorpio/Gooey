# 10: Selection, copy and search in scrollback

Status: ready-for-agent
Type: task
Blocked by: 02, core-framework 55 (drag gestures) and 50 (keyboard events), and the core text editing milestone (clipboard), not yet ticketed

**What to build:** a user selects text with the mouse or keyboard, copies it, and searches the whole scrollback, as in any good terminal.

- [ ] Selection by drag, double-click (word) and triple-click (line), plus rectangular selection with a modifier.
- [ ] Copy puts the selected text on the clipboard with soft wraps joined.
- [ ] Search finds matches across the scrollback, highlights them, and moves between them.
- [ ] Selection and search are exposed as Commands, so Key Bindings and Agents can use them.
- [ ] Tests cover each selection mode, copy and search through the headless window.
