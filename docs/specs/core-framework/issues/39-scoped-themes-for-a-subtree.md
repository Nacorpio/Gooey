# 39: Scoped Themes for a subtree

Status: resolved
Type: task
Blocked by: 37

**What to build:** a Component provides a Theme to its subtree, such as a game HUD styled differently from its menus (ADR-0014).

- [x] A Component provides a Theme (and a Variant) to its subtree with the Environment mechanism of ticket 17; the nearest Theme wins and sibling subtrees are not affected.
- [x] A scoped Theme can name the enclosing Theme as its base, so it overrides only some Tokens.
- [x] Changing the enclosing Theme restyles the scoped one where it inherits, and not where it overrides.
- [x] Resolving a scoped Theme happens when it is provided or changes, never per frame.
- [x] A headless test draws two sibling subtrees with different Themes and checks each.
- [x] The styling guide explains scoping.

## Comments

- Public API: `ComponentSetup.ProvideTheme(Theme)`, `ProvideTheme(Func<Theme, Theme>)` and `ProvideThemeVariant(ThemeVariant)`. A scoped Theme is made from the enclosing one with `theme.Derive().With(...)`, which is what makes it inherit.
- The scoped Theme is a `Signal<Theme>` that is written when the enclosing Signal is, so the replaced enclosing Theme reaches `Watch` Signals below it; the function runs then, never per frame.
- Without an enclosing Theme, `ProvideTheme(Func)` throws an `InvalidOperationException` that names `WithTheme`.
- Tests: `ThemeSwitchingTests` (sibling subtrees, following and overriding, no enclosing Theme, a subtree Variant).
