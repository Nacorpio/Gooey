# 40: Styles per Part with state selectors

Status: ready-for-agent
Type: task
Blocked by: 37

**What to build:** a Component declares its Parts, gives each a Style per interaction state, and an Element changes look when its state changes without any code running per frame (ADR-0005).

- [ ] A Part is a named region of a Component; a Style is the appearance of one Part in one state, with fill, border, corner radius, opacity and text properties read from Tokens.
- [ ] The states are idle, hover, pressed, focused, disabled and inactive window, which can combine, and the Style for a combination is chosen by a documented rule.
- [ ] Styles are built once, when the Element is created or the Theme changes, into flat tables; a state change swaps one index and redraws only that Element.
- [ ] Setting a state is a public call, so tests, Behaviors and the input of M4 use the same path.
- [ ] Changing a state allocates nothing, and a dense headless window of 1,000 stateful Elements measures 0 bytes allocated in steady frames after a state change.
- [ ] There are no selectors that reach across Elements (ADR-0019).
- [ ] The styling guide explains Parts, states and the flat tables.
