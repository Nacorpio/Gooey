# 05: Toggle Button, Checkbox and Switch

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** the Toggleable Behavior and three Components built on it.

- [x] Toggleable is a public Behavior bound to a Boolean Signal, tested on a bare Box.
- [x] Toggle Button, Checkbox and Switch toggle by pointer, Space and their Command.
- [x] Checkbox supports a mixed state.
- [x] Each reports its role and checked state in its declared Automation semantics.
- [ ] The done-checklist is met for each: states, golden-image grid, dense Scenario, docs.

## Comments

Not resolved: the done-checklist items that need Windows stay open (golden images, frame time of the Scenario). Everything else is done and tested on Linux.

**Done**

- **Toggleable:** a public Behavior (`Gooey.Components`) bound to a `Signal<bool>` and an optional mixed Signal. It sits on a `Pressable`, so a click, Space and `Toggleable.Toggle()` end in one flip and one `Toggled(bool)` event. `AddToggleable` attaches a Pressable and a Toggleable to any Element or Box. `ToggleableTests` covers it on a bare Box: pointer, Space, the method, Enter, disabled, a Signal written from elsewhere, mixed, Automation, and 0 bytes allocated per toggle.
- **The value is a Style Variant:** the Toggleable sets `ToggleVariants.Checked` or `Mixed` (the unchecked look is the default) on the Stylers it is given, instead of adding a state to `InteractionState`. That keeps the 64-row table of every Part Style as it is, and a Part Style declares the looks of a box that is on next to its hover and pressed looks. Choosing a Variant takes an existing table and allocates nothing.
- **`Pressable.InvokesOnEnter`:** new, default `true`. A Checkbox and a Switch set it to `false`, as native ones are toggled by Space only, so Enter reaches a default button.
- **Toggle Button:** `ToggleButton.Create(setup, ToggleButtonProps(label, isChecked))` is built from the new internal `Button.Build`, so it has every Part and state of a Button, with an optional icon. It looks like the `Variant` of its props (Secondary by default) while off, and primary while on.
- **Checkbox:** a row with a focus ring, a border, a face, a check mark and a label, all Parts of `CheckboxParts`. The Behaviors sit on the row, so the label toggles it too. The check mark is a glyph of the icon font from ticket 04, and a mixed Checkbox (`CheckboxProps.IsMixed`) shows a dash; toggling it clears the flag and checks it, as native Checkboxes do.
- **Switch:** a row with a focus ring, a border, a track, a thumb and a label (`SwitchParts`). The thumb sits at the start of the track while off and at the end while on, by the justification of the track's layout, so a mirrored flow direction mirrors it with no code; a test checks both directions. Toggling allocates nothing (the two layouts are made once).
- **Command:** each takes `OnToggle` (a `CommandInvocation` run through the window's Command registry) and `OnToggleAction` (a lambda that gets the new value), which run after every toggle in that order, whether the pointer, Space or `Toggle()` caused it. A test shows the three give the same sequence.
- **Automation:** new roles `ToggleButton`, `Checkbox`, `Switch` and `Image`, and new states `Checked` and `Mixed`. `ToggleButtonProps`, `CheckboxProps` and `SwitchProps` declare them from their Signals, and `Toggleable.Automation` follows the Signals while mounted. As for the Button these are data until the Automation Tree exists.
- **Tokens:** `size.checkbox` (16), `size.switch-width` (32) and `size.switch-height` (18). Rows are never lower than `size.hit-target-minimum`.
- **States and grid:** `ToggleButtonSheet`, `CheckboxSheet` and `SwitchSheet` (rows of looks by 7 states) are checked in 18 sheets each by `ComponentSheetTests`: every quad and Glyph Run of every cell against the Part Style it should be drawn by. A mutation that stopped the Toggleable setting the Variant failed the Toggle Button and Switch sheets.
- **Dense screen:** hovering one of 360 toggles damages only that toggle, and clicking toggles in a dense screen allocates 0 bytes per frame. The Scenario `--toggle` (`ToggleScenario`, 1,080 toggles, each step moves onto the next and clicks it) runs over the recording backend in a test, presents one frame per click and allocates 0 bytes.
- **Docs:** `docs/humans/12-built-in-components.md` has the new section on the toggles, and `06-styling-and-themes.md` mentions the toggle Variants.

**Remains (needs Windows)**

- [ ] The done-checklist: the golden images and the frame time of the Scenario, as for ticket 04. Record the images into `tests/Gooey.Tests/Golden/toggle-button`, `checkbox` and `switch`, and run `Gooey.Scenarios --toggle` on Windows to record its baseline.

**Notes**

- "Their Command" is read as the Command each Component runs when it toggles (`OnToggle`), the same way the Button's `OnInvoke` is. A Command that toggles a Component from outside can call `Toggleable.Toggle()`, or write the Signal.
- `Radio Group` (06) can reuse `Pressable` and the Variant approach, but not `Toggleable`: a radio is selected through its group, not toggled.
