# 10: Automation, golden images and Scenarios

Status: ready-for-agent
Type: task
Blocked by: 05, 07, 08, 09

**What to build:** proof that Stage 1 is usable by Agents, looks right and stays within budget.

- [ ] `code.applyEdits`, `code.find`, `code.goToLine` and `code.format` are Commands with generated schemas (ADR-0010).
- [ ] Agent edits land on the Undo Stack with the Agent Badge.
- [ ] Golden images (WARP) of the gutter, folding, the minimap, sticky scroll and the find bar, at each Density, light, dark, high contrast and right-to-left.
- [ ] Scenarios (ADR-0012): typing in a 100,000-line file with highlighting on, scrolling a 1 GB read-only file and scrolling across a 1 MB line, each at a p99 frame time under 8 ms and 0 bytes allocated per frame or keystroke after warm-up.
