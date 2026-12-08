# 02: Button, the first Component through the whole checklist

Status: ready-for-agent
Type: task
Blocked by: 01, core-framework track B (Command registry, tickets 06 and 07), and core-framework 46 to 48, 50, 51 and 55 (input: pointer, Behaviors, hover and pressed, keyboard, focus, click gestures)

**What to build:** a Button that meets every item of the spec's done-checklist, together with the public Behaviors and test tooling every later Component reuses.

- [ ] Pressable, Focusable and Hoverable are public Behaviors. Tests attach them to a bare Box and show keyboard activation, pointer press and hover through the headless window.
- [ ] Focus has `focus` and `focus-visible` states; the focus ring shows only after keyboard navigation.
- [ ] Button takes a props record with a label, an optional icon Slot, a `StyleVariant` (`ButtonVariants` lists primary, secondary, ghost and danger) and an `OnInvoke` Command. Invoking by pointer, Enter, Space or the Command gives the same result.
- [ ] Every state is styled per Part: hover, pressed, focus, focus-visible, disabled, inactive window.
- [ ] One test definition generates the golden-image grid (states × Style Variants × Theme Variants × Densities × both directions), rendered on WARP with a small tolerance.
- [ ] The recording backend shows that hovering one Button in a dense screen redraws only that Button.
- [ ] A Scenario of a dense screen of Buttons stays within its Performance Budget and allocates 0 bytes per frame once mounted.
- [ ] Transitions for state changes and the Automation role, name and state are declared as data.
- [ ] `docs/humans/06-styling-and-themes.md` uses the `StyleVariant` struct, and a guide section explains built-in Components and public Behaviors.
