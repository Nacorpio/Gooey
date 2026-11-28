# 07: Keyboard, Automation and Agents

Status: ready-for-agent
Type: task
Blocked by: 03, and core-framework M7 (Automation), not yet ticketed

**What to build:** forms work fully from the keyboard, read well with a screen reader, and Agents fill them under the same rules as users (ADR-0008, ADR-0010).

- [ ] Enter in a single-line Field runs the Form's default button; Ctrl+Enter submits from a multi-line Field.
- [ ] Esc cancels when the Form is hosted in a Dialog, once components Wave 3 exists.
- [ ] Tab order follows the visual order, also right-to-left.
- [ ] Each Field exposes its label, help (described-by), required and invalid states, and its error through Automation.
- [ ] Agents fill Fields through Automation values, and the same Validators and display policy run.
- [ ] `form.submit` carries the Form's Command Risk, so an Agent submitting a risky Form makes the user confirm.
- [ ] Tests cover each key, the Automation Tree and an Agent fill and submit.
