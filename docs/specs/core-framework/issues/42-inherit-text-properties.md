# 42: Inherit text properties

Status: resolved
Type: task
Blocked by: 40

**What to build:** font and text color inherit down the tree as in CSS, so a Component sets them once for its subtree, and nothing else inherits (ADR-0019).

- [x] Font family, size, weight, style and text color set on an Element apply to every Text below it that does not set its own.
- [x] Appearance such as fill, border and opacity does not inherit.
- [x] A Text that sets its own value overrides the inherited one, and removing it restores the inherited one.
- [x] Inheritance is resolved when Elements are created or a value changes, never per frame, and allocates nothing in steady frames.
- [x] A change of an inherited value invalidates only the Texts below that read it.
- [x] The styling guide explains inheritance.

## Comments

- Public API: `Element.TextFont` and `Element.TextColor` (and the same on `Box`), nullable, for the Texts below; `AddText(origin, content)` without a font and color on `Element`, `Box`, `Image` and `ComponentSetup`; `Text.ResetFont()` and `Text.ResetColor()`. Setting `Text.Font` or `Text.Color`, or adding a Text with both, gives it values of its own.
- `Font` has only a family and a size, so "weight" and "style" are not inherited yet; they will be when `Font` gets them.
- A Text with no color above it is black (the CSS initial value). A Text with no font above it is refused with an `InvalidOperationException` that names `TextFont`, since there is no sensible default font across platforms.
- Clearing a value hands the Texts the one from further up. Where nothing is above, Texts keep their font and become black.
- The walk follows the Element links, so it needs no stack, and passes over subtrees that set their own value, as the flow direction does. Setting values for 1,000 Texts allocates 0 bytes on the UI thread (tested).
- Setting a value invalidates only the Texts that read it, with the `ElementChanged` cause; the damage test checks one of two subtrees.
- Tests: `TextInheritanceTests`.
