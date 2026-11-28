# Forms and flows: Forms, Fields, validation, the Wizard and the Stepper

Status: ready-for-agent

Grilled with the author on 2026-11-28 in two rounds; every recommendation was accepted. This is the third Component category spec listed in the components spec's Further Notes. It builds on the core framework spec (Signals, Commands, Automation, generators), the components spec (Wave 2 inputs, Wave 3 Dialog) and the window-chrome spec (the `window.close` Command Risk). The data-views spec uses its Field rules for cell editing, and the element-reviewer spec's wizard is built on its Wizard.

## Problem Statement

Every app collects input: sign-in, settings, profiles, orders, and multi-step flows such as setup and onboarding. Gooey has inputs (Text Box, Number Box, Select) but nothing that ties them together. An app developer has to bind each input to a model by hand, write validation and decide when to show errors, keep labels, help and error text linked for screen readers, move focus to the first problem, warn about unsaved changes, and build multi-step wizards with branching and resume from scratch. Most frameworks leave these to the app or do them with reflection that breaks under NativeAOT. Gooey's own Element Reviewer needs a wizard with adaptive pages, skipping and resume, and the Data Grid needs validation for cell editing.

## Solution

Seven Components in `Gooey.Components`:

- **Form**: binds the app's record through Signals, tracks which Fields changed, were visited and are valid, and submits through a Command.
- **Field**: a label, an input Slot, help text, a validation message and a required marker, linked for screen readers.
- **Fieldset** and **Form layout**: group and arrange Fields, with labels above by default.
- **Error Summary**: links to every invalid Field after a submit attempt.
- **Wizard**: steps declared as data, with validation gates, branching, skipping and save and resume.
- **Stepper**: shows progress through steps, inside a Wizard or on its own.

Validation runs through Validator Strategies, synchronous or asynchronous, with rules that can come from attributes compiled without reflection. When errors appear is a replaceable policy. Agents fill Forms through the same Automation values as users, so the same rules apply to both.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. Forms | components Wave 2 (Text Box, Number Box), core Text editing | Form, Field, Fieldset, Form layout, Validators and the attribute generator, the display policy, the Error Summary, keyboard, Automation and Agents |
| 2. Wizard and Stepper | Stage 1 | The Wizard with steps as data, gates, branching, skipping, the Wizard State Store and its Commands; the Stepper. Unblocks element-reviewer Stage 2 |

Tickets are written for Stage 1 only.

## User Stories

### Forms and Fields

1. As an app developer, I want to bind a Form to my record so that each Field reads and writes one of its values, so that I do not wire inputs by hand.
2. As an app developer, I want every Field to have a label, help text, a required marker and a place for its error, laid out the same way, so that my forms look consistent.
3. As an app developer, I want to group Fields under a titled Fieldset, so that long forms stay organized.
4. As a user, I want labels above Fields by default, and as an app developer the option of labels beside them in an aligned column, so that forms fit both dense and wide screens.
5. As a user on a wide window, I want Fields to flow into columns, so that a long form uses the space.
6. As a user in a right-to-left language or with long translations, I want forms that still lay out cleanly, so that my language is not an afterthought.
7. As a user, I want forms to follow my Density, so that compact mode shows more Fields at once.

### Validation

8. As an app developer, I want built-in rules (required, length, range, pattern) and my own rules per Field, so that I validate most input without code.
9. As an app developer, I want asynchronous rules, such as "is this user name free?", that cancel when the user keeps typing, so that I can check with a server without races.
10. As an app developer, I want rules that compare Fields, such as "end date after start date", so that the whole Form is consistent.
11. As an app developer, I want to declare rules as attributes on my record and have them compiled without reflection, so that validation works under NativeAOT.
12. As a user, I want errors to appear after I leave a Field or try to submit, and then update as I type, so that I am not scolded while still typing.
13. As an app developer, I want to replace when errors appear, so that my app can, for example, validate only on submit.
14. As a user, I want each error shown under its Field with an icon and text, so that I see what is wrong without relying on color.
15. As a user, I want focus to move to the first invalid Field when I submit, and an optional summary at the top that links to each problem, so that I can fix everything quickly.

### Submitting and state

16. As a user, I want the submit button disabled while the Form is invalid, or as an app developer the option to show all errors when it is clicked, so that I know why I cannot submit.
17. As a user, I want Enter to submit a single-line Field's Form and Ctrl+Enter to submit from a multi-line Field, so that I do not reach for the mouse.
18. As a user, I want to be asked before closing a window with unsaved changes, so that I do not lose my work.
19. As an app developer, I want submit and reset as Commands, so that buttons, Key Bindings and Agents share them.

### Accessibility and Agents

20. As a screen reader user, I want each Field's label, help, required state and error read together, so that I know what to enter and what went wrong.
21. As a keyboard user, I want Tab to follow the visual order, also in right-to-left layouts, so that I move through the form predictably.
22. As an Agent author, I want my Agent to fill Fields the way a user does, with the same validation, and to be asked before submitting a risky Form, so that Agents cannot bypass rules.

### Wizard and Stepper

23. As an app developer, I want to declare a Wizard's steps as data, each with a title, content, a validation gate and an optional condition, so that I build multi-step flows without managing navigation myself.
24. As an app developer, I want steps that appear or disappear based on earlier answers, so that a flow can branch and adapt.
25. As a user, I want to skip steps that do not apply to me when the app allows it, so that I am not forced through irrelevant pages.
26. As a user, I want Next blocked until the current step is valid, and Finish enabled only when every step is, so that I do not finish with bad data.
27. As a user, I want to be asked before cancelling a Wizard I have filled in, so that I do not lose my answers by mistake.
28. As a user, I want to stop a long Wizard and resume later where I left off, so that I can finish it in several sittings.
29. As an app developer, I want to store a Wizard's progress in my own store, so that resume works with my app's data.
30. As a user, I want to see my progress as "Step 3 of 7" and a Stepper at the side or top, so that I know how far I am.
31. As a user, I want to go back to any completed step from the Stepper, so that I can change an earlier answer.
32. As an app developer, I want a Stepper on its own, for example for checkout progress, so that I show steps without a Wizard.
33. As a keyboard user, I want Alt+B and Alt+N for Back and Next, and Enter to go to the next step, so that a Wizard works without a mouse.
34. As a screen reader user, I want the new step's title and position announced and focus moved to its first Field, so that I know where I am.
35. As an Agent author, I want Back, Next, Skip, Finish and Cancel as Commands, so that my Agent moves through a Wizard the way a user does.

### Contributors

36. As a contributor, I want fake validators that are slow, failing and cancellable, driven by a virtual clock, so that asynchronous validation and debounce are tested exactly.
37. As a contributor, I want a Scenario of a dense 200-Field form, so that typing with live validation stays within the frame budget and allocates nothing per keystroke.

## Implementation Decisions

### Components and packages

- Form, Field, Fieldset, Form layout, Error Summary, Wizard and Stepper live in `Gooey.Components`. The attribute rules generator lives in `Gooey.Generators`.

### Form

- The Form binds the app's record through Signals; each Field reads and writes one value through a typed accessor, never reflection.
- The Form tracks, per Field and in total, whether the value changed, whether the Field was visited (lost focus once), and whether it is valid.
- `form.submit` and `form.reset` are Commands (ADR-0010). Submit is disabled while the Form is invalid; an option keeps it enabled and shows every error when clicked.
- A changed Form reports unsaved state to its window, so the `window.close` Command Risk (`docs/specs/window-chrome/spec.md`) asks before closing.

### Validation

- A **Validator** is a public Strategy attached to a Field. It runs synchronously, or asynchronously as a `ValueTask` that is cancelled when the value changes again, after a debounce set by a Token.
- Built-in rules: required, length, range, pattern and custom. Cross-field rules attach to the Form.
- Rules can be declared as attributes on the app's record; a generator compiles them into Validators without reflection, and reports invalid use as a compiler diagnostic.
- **When errors show** is a public display policy Strategy. The default shows a Field's error after the Field first loses focus or on a submit attempt, and live after that.

### Messages

- An error appears under its Field with an icon and text, never color alone, and is linked to the Field through Automation (described-by, with an invalid state).
- On a submit attempt, focus moves to the first invalid Field. An optional Error Summary at the top lists every error, each linking to its Field.
- Message strings are localizable through the components spec's string resources.

### Layout

- Labels sit above Fields by default. An option puts them beside Fields, in one aligned label column.
- Fields flow into columns by the container's width.
- A Fieldset groups Fields under a legend.
- Everything follows Density and lays out correctly right-to-left.

### Keyboard

- Enter in a single-line Field runs the Form's default button; Ctrl+Enter submits from a multi-line Field.
- Esc cancels when the Form is hosted in a Dialog.
- Tab order follows the visual order, also in right-to-left layouts.

### Agents

- Agents fill Fields through Automation values, the same path as user input, so the same Validators and display policy run.
- `form.submit` carries the Form's Command Risk, so an Agent submitting a risky Form makes the user confirm first (ADR-0010).

### Wizard (Stage 2)

- Steps are declared as data. Each step has an ID, a title, content, a validation gate (its Fields, or a custom check), an optional visibility condition and a "can skip" flag.
- Visibility conditions give branching and adaptive steps; the element-reviewer's pages that adapt to the Component kind use them.
- Step state lives in Signals, so the visible step list and the total update as answers change.
- Commands: `wizard.back`, `wizard.next`, `wizard.skip`, `wizard.finish` and `wizard.cancel`. Next is blocked by the current step's gate, with errors shown by the display policy. Finish is enabled only when every visible step that was not skipped is valid. Cancel asks first when anything changed.
- A public **Wizard State Store** Strategy saves and restores the current step, the answers and the skipped steps; the element-reviewer's Review Record store plugs in here.
- The Stepper sits at the side (vertical), at the top (horizontal) or is hidden, by a property. Progress text such as "Step 3 of 7" follows branching. Steps change with a transition from a Motion Token, and with none under reduced motion.
- A Wizard can be hosted in a Dialog, in its own window or inline.
- Alt+B and Alt+N are access keys for Back and Next; Enter runs Next unless focus is in a multi-line Field. A step change is announced with the step's title and position, and focus moves to its first Field.

### Stepper (Stage 2)

- Usable on its own as well as inside a Wizard.
- Step states: completed, current, error, skipped and upcoming, each with its own icon as well as color.
- Users can go back to completed steps by clicking them; going forward is allowed only when the app permits it.
- Automation: a list, with the current step marked.

### Glossary

- `CONTEXT.md` gains a Forms section with Form, Field, Validator, Display Policy, Wizard, Wizard Step and Stepper.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: the bound record's values, which errors show and where, focus, Command availability, the Automation Tree and allocations.
- **The headless window in `Gooey.Testing`** is the main seam. Typing goes through the public text input path, and Tab drives focus changes.
- **Fake Validators**, supplied through the Validator Strategy, are slow, failing and cancellable. The Animation Clock drives the debounce exactly.
- **A fake display policy** through its Strategy tests that the policy is honored.
- **Generator snapshot tests** check the Validators compiled from attributes and the diagnostics for invalid use.
- **Golden images** (WARP) of Field states (empty, filled, invalid, disabled, read-only, required), each layout, each Density, right-to-left, light, dark and high contrast.
- **Automation Tree assertions** for described-by, invalid and required, and Agent fills through Automation values.
- **Scenario** (ADR-0012): a 200-Field form at compact Density, typing with live validation and submitting with every Field invalid, at a p99 frame time under 8 ms and 0 bytes allocated per keystroke after warm-up.
- **Stage 2** adds Wizard tests for branching, skipping, gates, cancel confirmation, and save and resume through a fake Wizard State Store.
- **No test-only hooks.**

## Out of Scope

- A form designer or drag-and-drop form builder.
- Forms generated from JSON Schema at runtime: UI Documents (`docs/specs/ui-documents/spec.md`) cover generated UI.
- Specialized inputs (Search Box, Tag Box, Masked Box, Rating, File Drop Zone and others): the Advanced inputs spec (`docs/specs/advanced-inputs/spec.md`).
- Date and time inputs: the Date and time spec (`docs/specs/date-and-time/spec.md`); its pickers work as Fields.
- Rich text Fields: the Rich text editing category spec.

## Further Notes

- Stage 1 is ticketed under `issues/`; Stage 2 is ticketed when it becomes next, and before element-reviewer Stage 2.
- The data-views spec's cell editing (its Stage 2) uses this spec's Validators and display policy.
