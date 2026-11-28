# 10: Progress Bar, Progress Ring, Spinner, Badge and Component strings

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** the feedback Components of Wave 1, and the `IComponentStrings` value that holds text built into Components.

- [ ] `IComponentStrings` is read from the Environment with an English default; an app can replace it or fill it from `.resx` resources under NativeAOT.
- [ ] The Spinner's accessible name ("Loading") comes from `IComponentStrings`; a test with a fake strings value shows the replacement.
- [ ] Progress Bar and Progress Ring show determinate and indeterminate progress bound to a Signal.
- [ ] Indeterminate motion is declared as Animation data that reduced motion shortens or stops once core M6 lands.
- [ ] Badge shows a count or a dot, with Style Variants.
- [ ] The done-checklist is met for each: golden-image grid, dense Scenario, docs.
