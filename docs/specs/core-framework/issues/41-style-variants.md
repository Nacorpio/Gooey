# 41: Style Variants

Status: ready-for-agent
Type: task
Blocked by: 40

**What to build:** a Component author declares named Style Variants, such as primary and danger, a Component's user picks one by name, and each Theme decides how it looks.

- [ ] A string-backed `StyleVariant` struct names a Variant; a Component exposes its well-known Variants as static members, and Themes and Extensions can define more.
- [ ] A Theme styles a Variant per Part and state; a Theme that does not style a Variant falls back to the Component's default look.
- [ ] A Variant is chosen when the Element is created or changed and is part of the flat table lookup, so nothing resolves per frame.
- [ ] An unknown Variant name is reported with the Component and Variant names, and the default look is used.
- [ ] A headless test draws one Part in two Variants and checks both.
- [ ] The styling guide explains Style Variants.
