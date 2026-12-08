# 50: Keyboard events reach the focused Element

Status: resolved
Type: task
Blocked by: 47

**What to build:** keys go to one Element, the focused one. This is the first slice of keyboard use: delivery, one focus and a visible focus ring.

- [x] The platform layer converts key down, key up and character input into Input Events, with a key from a layout-independent set, the typed text, modifiers and whether it is a repeat. IME composition is not part of this ticket (text editing milestone).
- [x] A window has at most one focused Element. Clicking a focusable Element focuses it, and a key Input Event is routed to the focused Element and bubbles up (ticket 47). With no focus, it goes to the root.
- [x] An Element opts in to focus. Focus is lost when the Element is removed or disabled, and the window then has no focus.
- [x] The Focused state is set on the focused Element, so Part Styles for it apply (ticket 40). The Gooey Theme's focus ring Tokens draw the ring without per-frame code.
- [x] A headless test sends keys and checks routing, bubbling, focus on click and focus loss on removal.
- [x] Delivering a key allocates nothing, and `docs/humans/04-input.md` shows the real API.

## Comments

- **Public API:** in `Gooey.Input`: `KeyInput` (kind, `Key`, `Rune` character, modifiers, repeat flag, timestamp; `Stroke` gives the `KeyStroke` without allocating), `KeyEventKind`, `Key` (layout-independent set), `KeyNames` (name of a key as `KeyStroke.Key` writes it, and back), `KeyBehavior`, `Focusable`, `IFocusObserver`, `FocusChange`, `FocusChangedHandler`. `InputEvent` gets a key case (`InputEventKind.Key`, `TryGetValue(out KeyInput)`), still a `[Union]` struct that does not box. `Element`, `Box` and `Text` get `IsFocusable`, `IsEnabled`, `IsFocused`, `Focus()`, `Blur()` and `AddFocusable(PartStyler?)`; `Window` gets `FocusedElement`, `ClearFocus()` and the `FocusChanged` event. `HeadlessPlatform`, `HeadlessWindow` and the test `FakeFontScene` get `SendKey`, `PressKey` and `SendText`.
- **Typed text:** a character report holds one `System.Text.Rune`, so there is no string per event and a surrogate pair is one character; `Win32Window` joins the two `WM_CHAR` messages of a pair. Control characters are not character reports.
- **Focus:** the store keeps one focused Element and two columns (focusable, disabled). A press focuses the nearest focusable Element at or above the hit one (none when it or an ancestor is disabled, and a press over nothing clears focus). Removal clears focus in the store, and the window tells subscribers right after `RemoveElement` and at the start of each frame. Disabling an Element, or one above it, clears focus too. `IsEnabled` is new here and only gates focus; ticket 48 may want it to set `InteractionState.Disabled`.
- **Focused state:** `Focusable` sets `InteractionState.Focused` on a `PartStyler`. A Part Style has no outline property, so the focus ring is a Box behind the control that fills with `color.focus-ring` in the Focused state (shown in `docs/humans/04-input.md` and tested with the Gooey Theme); no code runs per frame.
- **Windows platform:** `Win32Window` converts `WM_KEYDOWN`, `WM_KEYUP`, `WM_SYSKEYDOWN`, `WM_SYSKEYUP` and `WM_CHAR`. System keys are also left to the default handling so Alt+F4 still works. It compiles on Linux but was not run on Windows.
- **Not done here:** IME composition, focus navigation with Tab (51), delivering keys to Key Bindings (52).
- **Allocation:** 1,000 rounds of key down, key up, repeat and typed text (including a surrogate pair) through an Interceptor and two Behaviors allocate 0 bytes (`KeyboardFocusTests`).
