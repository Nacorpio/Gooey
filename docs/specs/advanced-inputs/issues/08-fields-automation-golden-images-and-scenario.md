# 08: Fields, Automation, golden images and the Autocomplete Scenario

Status: ready-for-agent
Type: task
Blocked by: 02, 03, 05, 06, 07, and core-framework M7 (Automation), not yet ticketed

**What to build:** Stage 1 is closed by Form integration, Automation, a visual matrix and a Scenario of fast typing against a huge source.

- [ ] Every Stage 1 input works inside a forms-and-flows Field, with values flowing through the Form.
- [ ] Roles `combobox`, `listbox`, `option` and `searchbox`, with positions and values announced (ADR-0008); Agents fill the inputs through Automation values and the same Validators run.
- [ ] Golden images (WARP) of every Stage 1 Component's states, each Density, right-to-left, light, dark and high contrast.
- [ ] A Scenario (ADR-0012): typing into Autocomplete against a simulated remote source of 1,000,000 items, at 0 bytes allocated per keystroke after warm-up and a p99 frame time under 8 ms.
