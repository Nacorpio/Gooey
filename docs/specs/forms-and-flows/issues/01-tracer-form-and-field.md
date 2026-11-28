# 01: Tracer: a Form with one Field

Status: ready-for-agent
Type: task
Blocked by: components Wave 2 (Text Box), and core-framework 06 (Command registry)

**What to build:** an app binds a Form to its record, shows a required Field with a label and a Text Box, sees an error under it when empty, and submits through a Command.

- [ ] A Form binds the app's record through Signals; a Field reads and writes one value through a typed accessor, never reflection.
- [ ] A Field has a label, an input Slot, help text, a required marker and an error area.
- [ ] A required rule shows an error under the Field with an icon and text.
- [ ] `form.submit` is a Command; it runs the app's submit handler only when the Form is valid.
- [ ] Tests type through the public text input path in a headless window and check the record, the error and the Command.
