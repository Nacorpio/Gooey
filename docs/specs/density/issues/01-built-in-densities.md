# 01: Built-in Densities, set for the app or a subtree

Status: ready-for-agent
Type: task
Blocked by: core-framework M5 (Tokens, scoped Themes), not yet ticketed

**What to build:** a user or app chooses compact, normal or roomy, and the whole app, or one subtree such as a message list, becomes more compact or more spacious without any Component changing. Density is an axis of the Theme, next to Theme Variants (ADR-0014).

- [ ] Compact, normal and roomy are built in, with normal as the default.
- [ ] A Theme defines its spacing Tokens per Density, as a multiplier on the normal values or as explicit values, and Densities combine freely with every Theme Variant.
- [ ] Density is set through the Environment for the whole app or for a subtree.
- [ ] Spacing, padding, gaps, row heights and control heights follow Density; text size does not, and Components declare which of their metrics follow it.
- [ ] Hit targets and focus indicators never shrink below the accessibility minimum.
- [ ] Changing Density rebuilds Style tables once and runs layout once, and frames afterwards allocate 0 bytes (ADR-0005).
- [ ] Golden images show a sample screen at each Density, and a subtree with its own Density.
