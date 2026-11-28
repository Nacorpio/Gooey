# 07: Document state

Status: ready-for-agent
Type: task
Blocked by: 05, components 05 (Toggle Button, Checkbox, Switch)

**What to build:** a document keeps its own small state, which controls bind to two-way.

- [ ] A `state` block declares typed values with initial values.
- [ ] Two-way properties, such as a Checkbox's checked state, bind to state values, and display properties read them.
- [ ] A binding to an undeclared state value, or one of the wrong type, is an error.
- [ ] State belongs to one rendered document; other documents in the same host cannot see it.
- [ ] Tests toggle a Checkbox through the headless window and assert on a Label bound to the same state value.
