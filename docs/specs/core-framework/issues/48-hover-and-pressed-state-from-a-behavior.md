# 48: Hover and pressed state from a Behavior

Status: ready-for-agent
Type: task
Blocked by: 47

**What to build:** a Component reacts to the pointer: hovering and pressing change how its Parts look through the Part Styles of ticket 40, with no per-frame code.

- [ ] A built-in Behavior sets Hover when the pointer is over an Element and Pressed while a button is down on it, and clears them when the pointer leaves or the press ends, through the Styler's state.
- [ ] Pressing captures the pointer to the Element until release, so the press ends on it even when the pointer left, and the Element is told when capture is lost (window deactivated, input cancelled).
- [ ] Touch and pen have no hover; they set Pressed only.
- [ ] A Disabled Element does not react, and sets no Hover or Pressed.
- [ ] A change of state invalidates the Element with an Invalidation Cause that names the state, and an Element whose state did not change is not invalidated.
- [ ] A headless test moves and presses the pointer and checks the quads drawn for idle, hover, pressed and disabled.
- [ ] Reacting to moves allocates nothing; moving the pointer over 5,000 Elements stays within the frame budget.
