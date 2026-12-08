# 01: Built-in Densities, set for the app or a subtree

Status: resolved
Type: task
Blocked by: none (core-framework M5 is done)

**What to build:** a user or app chooses compact, normal or roomy, and the whole app, or one subtree such as a message list, becomes more compact or more spacious without any Component changing. Density is an axis of the Theme, next to Theme Variants (ADR-0014).

- [x] Compact, normal and roomy are built in, with normal as the default.
- [x] A Theme defines its spacing Tokens per Density, as a multiplier on the normal values or as explicit values, and Densities combine freely with every Theme Variant.
- [x] Density is set through the Environment for the whole app or for a subtree.
- [x] Spacing, padding, gaps, row heights and control heights follow Density; text size does not, and Components declare which of their metrics follow it.
- [x] Hit targets and focus indicators never shrink below the accessibility minimum.
- [x] Changing Density rebuilds Style tables once and runs layout once, and frames afterwards allocate 0 bytes (ADR-0005).
- [ ] Golden images show a sample screen at each Density, and a subtree with its own Density. (Deferred: golden images need Windows rendering; geometry assertions through the recording backend cover it for now.)

## Comments

- **Density:** a name-backed struct like `ThemeVariant`; `Compact`, `Normal`, `Roomy`, default `Normal`. Any other name is allowed and scales by 1 until a Theme sets a multiplier.
- **Marking:** `TokenRegistry.ScaleWithDensity(token, minimum)`. `Theme.Get(token, variant, density)` returns an explicit per-Density value if the Theme or a base sets one, else the normal value times `GetDensityScale`, floored at the minimum Token. Unmarked Tokens, and normal, read the plain value.
- **Defaults:** compact 0.75, roomy 1.25 (a Theme overrides with `WithDensityScale`). The Gooey Theme marks `space.1` to `space.8` and `size.control-height` (minimum `size.hit-target-minimum`).
- **Scoping:** `WithDensity` on the Environment (value or Signal) and `ComponentSetup.ProvideDensity` for a subtree; `Read` and `Watch` use the nearest Density.
- **Cost:** a Density change only writes the watch Signals whose value changed; 2,000 watchers allocate 0 bytes (`DensityTests`).
- **Not done:** golden images (Windows only); per-Part Style tables do not yet follow Density, since Part Styles hold colors and fonts, not spacing.
