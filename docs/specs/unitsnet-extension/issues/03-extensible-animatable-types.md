# Let Extensions make types they do not own animatable

Status: needs-triage
Type: task

ADR-0009 makes value types animatable through a static abstract interpolation member. UnitsNet's quantity types cannot implement a Gooey interface, because Gooey does not own them, so an Extension needs another way to provide interpolation for a type it does not own.

## What is needed

A way for an Extension to provide interpolation for a foreign type, for example an adapter registered at compile time, that keeps the guarantees of ADR-0009: no boxing, no reflection, and batched advancing.

The adapter is registered through `ExtensionContext`, as an animatable-types registry added in extensions Stage 3 (`docs/specs/extensions/spec.md`).

## Done when

- A test Extension makes a type it does not own animatable without changing that type.
- Animating that type allocates nothing per frame, measured.
