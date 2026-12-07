# 40: Styles per Part with state selectors

Status: resolved
Type: task
Blocked by: 37

**What to build:** a Component declares its Parts, gives each a Style per interaction state, and an Element changes look when its state changes without any code running per frame (ADR-0005).

- [x] A Part is a named region of a Component; a Style is the appearance of one Part in one state, with fill, border, corner radius, opacity and text properties read from Tokens.
- [x] The states are idle, hover, pressed, focused, disabled and inactive window, which can combine, and the Style for a combination is chosen by a documented rule.
- [x] Styles are built once, when the Element is created or the Theme changes, into flat tables; a state change swaps one index and redraws only that Element.
- [x] Setting a state is a public call, so tests, Behaviors and the input of M4 use the same path.
- [x] Changing a state allocates nothing, and a dense headless window of 1,000 stateful Elements measures 0 bytes allocated in steady frames after a state change.
- [x] There are no selectors that reach across Elements (ADR-0019).
- [x] The styling guide explains Parts, states and the flat tables.

## Comments

- Public API: `InteractionState` (flags), `PartStyle` (`Create`, `WithFill`, `WithCornerRadius`, `WithTextColor`, `WithFont`, `Resolve`, `TablesBuilt`), `PartStyleTable`, `ResolvedStyle`, `PartStyler` (`State`, `Set`) and `ComponentSetup.Style(Box|Text, PartStyle)`.
- The ticket lists border and opacity among the Style properties. Boxes cannot draw a border or an opacity yet, so a Style sets fill, corner radius, text color and font; add the other two to `PartStyle` and `ResolvedStyle` when the renderer gets them (ADR-0019 lists both).
- The rule for combined states (documented on `InteractionState`): per property, the highest-priority set state that names it wins, in the order disabled, pressed, hover, focused, inactive window, and else the idle value.
- A table has 32 rows, one for each combination of the five states, so choosing a Style is an index. Tables are cached per `PartStyle` for each Theme (weakly) and Variant; `TablesBuilt` shows that a thousand Elements and a Theme change build one table.
- The 1,000-Part test measures 0 bytes on the UI thread across the state changes and the frame after them. The render thread's allocation is not measured here; the M5 gate (ticket 45) measures both threads.
- Input does not set states yet: Hover, Pressed and Focused come from the M4 Behaviors, which will call `PartStyler.State`.
- Tests: `PartStyleTests`.
