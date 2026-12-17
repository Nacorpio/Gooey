# 02: Button, the first Component through the whole checklist

Status: ready-for-agent
Type: task
Blocked by: 01, core-framework track B (Command registry, tickets 06 and 07), and core-framework 46 to 48, 50, 51 and 55 (input: pointer, Behaviors, hover and pressed, keyboard, focus, click gestures)

**What to build:** a Button that meets every item of the spec's done-checklist, together with the public Behaviors and test tooling every later Component reuses.

- [x] Pressable, Focusable and Hoverable are public Behaviors. Tests attach them to a bare Box and show keyboard activation, pointer press and hover through the headless window.
- [x] Focus has `focus` and `focus-visible` states; the focus ring shows only after keyboard navigation.
- [x] Button takes a props record with a label, an optional icon Slot, a `StyleVariant` (`ButtonVariants` lists primary, secondary, ghost and danger) and an `OnInvoke` Command. Invoking by pointer, Enter, Space or the Command gives the same result.
- [x] Every state is styled per Part: hover, pressed, focus, focus-visible, disabled, inactive window.
- [ ] One test definition generates the golden-image grid (states × Style Variants × Theme Variants × Densities × both directions), rendered on WARP with a small tolerance.
- [x] The recording backend shows that hovering one Button in a dense screen redraws only that Button.
- [ ] A Scenario of a dense screen of Buttons stays within its Performance Budget and allocates 0 bytes per frame once mounted.
- [x] Transitions for state changes and the Automation role, name and state are declared as data.
- [x] `docs/humans/06-styling-and-themes.md` uses the `StyleVariant` struct, and a guide section explains built-in Components and public Behaviors.

## Comments

Not resolved: two checklist items need Windows (WARP) and stay open. Everything else is done and tested on Linux.

**Done**

- **Behaviors:** `Hoverable` and `Pressable` are new public Behaviors in `Gooey.Components`, with `AddHoverable` and `AddPressable` for any Element. `Focusable` is the existing core Behavior (`Gooey.Input`), not a copy: it now takes several Stylers, so a Component with a ring, a face and a label styles all three. `PressableTests` attaches them to a bare Box and covers Enter, Space, a click, touch, moving off while pressed, disabled, losing focus while Space is down, and Hover.
- **focus and focus-visible:** `InteractionState.FocusVisible` is new. `Focused` is now set whenever the Element has focus, and `FocusVisible` with it only while the ring shows (keyboard used last, or the Element takes text). Before, `Focused` meant what `FocusVisible` means now, so the ring Part of `docs/humans/04-input.md`, `KeyboardFocusTests` and two assertions of `FocusNavigationTests` moved to `FocusVisible`. `PartStyleTable` has 64 rows (was 32) and priority is Disabled, Pressed, Hover, FocusVisible, Focused, InactiveWindow.
- **Button:** `Button.Create(setup, ButtonProps)`, `ButtonProps` (label, `Icon` Slot, `Variant`, `OnInvoke` as a `CommandInvocation` run through the window's Command registry, `OnInvokeAction` lambda, `IsDisabled`, `Name`, `InitialState` for galleries), `ButtonVariants` (primary, secondary, ghost, danger) and `ButtonParts` (Part Styles of the ring, face and label). The face height and padding follow Density, also after mounting. `GooeyTokens` gained `color.danger-hover`, `color.danger-pressed` and `color.transparent`, set in all three Theme Variants.
- **States:** `ButtonStateGridTests` checks the ring, the face and the label of every state of every Style Variant in every sheet (3 Theme Variants x 3 Densities x 2 directions) against the Gooey Theme Tokens, over the recording backend and fake fonts. `ButtonGrid` is the one test definition the golden test uses too.
- **Dense screen:** `ButtonTests` hovers one of 540 Buttons in a 1920 x 1080 window and checks that every damage region lies within that Button, and that 200 hover frames allocate 0 bytes on the UI thread. The Button Scenario (`scenarios/Gooey.Scenarios/ButtonScenario.cs`, `--button`) also runs over the recording backend in a test and allocates 0 bytes.
- **Data:** `ButtonParts.Transitions` (`StyleTransition`) and `ButtonProps.Automation` / `Pressable.Automation` (`AutomationDeclaration`) declare Transitions and the Automation role, name and state as data.
- **Docs:** `docs/humans/06-styling-and-themes.md` uses the `StyleVariant` struct and the real Button API; `docs/humans/12-built-in-components.md` is the new guide on built-in Components and public Behaviors.

**Remains (needs Windows)**

- [ ] One test definition generates the golden-image grid, rendered on WARP with a small tolerance. `ButtonGoldenTests` renders all 18 sheets on WARP with Segoe UI, but no reference image exists yet and it was never run, so it skips itself. On Windows, run it once with `GOOEY_RECORD_GOLDEN=1`, review the PNGs in `golden-recorded` beside the test output, and copy them to `tests/Gooey.Tests/Golden/button`.
- [ ] A Scenario of a dense screen of Buttons stays within its Performance Budget and allocates 0 bytes per frame once mounted. The 0 bytes part is verified on the recording backend, but not the frame time. Run `Gooey.Scenarios --button` on Windows, record a baseline under `button` in `eng/performance-baselines.json` (its budget of 8 ms is a placeholder from the token stream Scenario), and add an `eng/Measure-Button.ps1` like the others.

**Notes**

- The window tells only the focused Element that it is inactive, so the inactive-window Style shows on the focused Button, not on every Button. Styling the others needs a window-level activation event.
- The Gooey Theme has no per-Part Tokens for Variants: they read role Tokens, so setting `color.accent` restyles every primary Button and every other thing that reads it.
- The Component analyzer (ticket 03) is not built, so `OnInvokeAction` is not checked yet.
