# 11: Automation tests for every Wave 1 Component

Status: ready-for-agent
Type: task
Blocked by: core-framework M7 (Automation), 02, 03, 04, 05, 06, 07, 08, 09, 10

**What to build:** tests that verify the Automation semantics each Wave 1 Component declared as data before the Automation Tree existed.

- [ ] Every Wave 1 Component reports the expected role, name and state in the Automation Tree, in every interaction state.
- [ ] Commands each Component offers can be invoked through the automation API with the same result as user input.
- [ ] A Label-named Element and an Icon Button report their names; a mixed Checkbox and a selected Radio report their state.
- [ ] Any mismatch found is fixed in the Component, not in the test.
