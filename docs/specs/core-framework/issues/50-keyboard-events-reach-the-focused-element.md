# 50: Keyboard events reach the focused Element

Status: ready-for-agent
Type: task
Blocked by: 47

**What to build:** keys go to one Element, the focused one. This is the first slice of keyboard use: delivery, one focus and a visible focus ring.

- [ ] The platform layer converts key down, key up and character input into Input Events, with a key from a layout-independent set, the typed text, modifiers and whether it is a repeat. IME composition is not part of this ticket (text editing milestone).
- [ ] A window has at most one focused Element. Clicking a focusable Element focuses it, and a key Input Event is routed to the focused Element and bubbles up (ticket 47). With no focus, it goes to the root.
- [ ] An Element opts in to focus. Focus is lost when the Element is removed or disabled, and the window then has no focus.
- [ ] The Focused state is set on the focused Element, so Part Styles for it apply (ticket 40). The Gooey Theme's focus ring Tokens draw the ring without per-frame code.
- [ ] A headless test sends keys and checks routing, bubbling, focus on click and focus loss on removal.
- [ ] Delivering a key allocates nothing, and `docs/humans/04-input.md` shows the real API.
