# 51: Focus navigation

Status: ready-for-agent
Type: task
Blocked by: 50

**What to build:** a keyboard user reaches every control, in a predictable order, and focus behaves as in the platform's guidelines.

- [ ] Tab and Shift+Tab move focus through focusable Elements in tree order, and an Element can set an explicit order. Elements that are not focusable, disabled or hidden are skipped.
- [ ] A focus scope groups Elements: arrow keys can move within a group (a toolbar, a list), and Tab leaves the group as one stop. A scope can trap focus, as a dialog needs, and returns focus to the Element that had it when the scope ends.
- [ ] Focus can be set from code, and an Element can ask for focus when it is mounted.
- [ ] Focus-visible: the ring shows after keyboard use and not after a pointer press, except on Elements that take text.
- [ ] When the window is inactive, the focused Element keeps focus and gets the InactiveWindow state; it regains the live state when the window is activated.
- [ ] Moving focus scrolls the Element into view in the scrollers above it.
- [ ] A headless test covers order, scopes, traps, restore, and skipping disabled Elements. `docs/humans/04-input.md` explains scopes.
