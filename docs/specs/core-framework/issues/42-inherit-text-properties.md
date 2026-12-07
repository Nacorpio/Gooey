# 42: Inherit text properties

Status: ready-for-agent
Type: task
Blocked by: 40

**What to build:** font and text color inherit down the tree as in CSS, so a Component sets them once for its subtree, and nothing else inherits (ADR-0019).

- [ ] Font family, size, weight, style and text color set on an Element apply to every Text below it that does not set its own.
- [ ] Appearance such as fill, border and opacity does not inherit.
- [ ] A Text that sets its own value overrides the inherited one, and removing it restores the inherited one.
- [ ] Inheritance is resolved when Elements are created or a value changes, never per frame, and allocates nothing in steady frames.
- [ ] A change of an inherited value invalidates only the Texts below that read it.
- [ ] The styling guide explains inheritance.
