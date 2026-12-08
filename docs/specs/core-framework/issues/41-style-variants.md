# 41: Style Variants

Status: resolved
Type: task
Blocked by: 40

**What to build:** a Component author declares named Style Variants, such as primary and danger, a Component's user picks one by name, and each Theme decides how it looks.

- [x] A string-backed `StyleVariant` struct names a Variant; a Component exposes its well-known Variants as static members, and Themes and Extensions can define more.
- [x] A Theme styles a Variant per Part and state; a Theme that does not style a Variant falls back to the Component's default look.
- [x] A Variant is chosen when the Element is created or changed and is part of the flat table lookup, so nothing resolves per frame.
- [x] An unknown Variant name is reported with the Component and Variant names, and the default look is used.
- [x] A headless test draws one Part in two Variants and checks both.
- [x] The styling guide explains Style Variants.

## Comments

- Public API: `StyleVariant` (string-backed; `Default` is the Component's own look and the default value), `PartStyle.WithVariant(variant, configure)`, `PartStyle.Resolve(theme, themeVariant, styleVariant)`, `PartStyler.Variant`, `ComponentSetup.Style(box|text, part, variant)`, `Theme.TryGet(token, variant, out value)` and `StyleDiagnostics.Reported`.
- A Theme "styles a Variant" by setting the Tokens the Variant names, which keeps ADR-0014 intact: a Theme sets Token values and nothing else. A Variant's Token takes over only where the Theme (or a base) sets it, so a Theme that styles nothing for a Variant, or no Theme, gives the default look.
- A Variant replaces the properties and states it sets; states it leaves out keep the Part's own look (so a danger Button that sets idle and hover still has the default pressed look unless it sets one).
- Tables are cached for each Theme (weakly), Theme Variant and Style Variant, so Parts in one Variant share one table and choosing a built Variant allocates nothing (tested for 1,000 Parts on the UI thread).
- An unknown Variant is reported once for each Part and Variant through `StyleDiagnostics` (standard error and the debugger when nobody subscribes), with the Part name, which carries the Component, and the Variant name.
- Tests: `StyleVariantTests`.
