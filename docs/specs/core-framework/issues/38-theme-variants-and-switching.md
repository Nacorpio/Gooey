# 38: Theme Variants and switching

Status: resolved
Type: task
Blocked by: 37

**What to build:** one Theme defines light, dark and high-contrast Theme Variants, and switching the Variant restyles the window once, not per frame.

- [x] A Theme defines Token values per Theme Variant; a Variant it leaves out takes the base Theme's Variant, and a Token a Variant leaves out takes the Theme's default value.
- [x] The active Variant is a Signal in the Environment, so only the Elements that read a Token that changed are redrawn when it is written.
- [x] Switching Variant rebuilds the resolved tables once and causes one layout pass, with no per-frame work.
- [x] The platform's light, dark or high-contrast setting can be passed in as the default; reading the real operating-system setting belongs to `desktop-integration` 03.
- [x] A headless test switches Variant and checks the drawn colors and the invalidation causes.
- [x] The styling guide explains Theme Variants.

## Comments

- Public API: `ThemeVariant` (string-backed; `Light`, `Dark`, `HighContrast`; the default value is light), `Theme.With(variant, token, value)` and `Theme.Get(token, variant)`, `ThemeEnvironment.WithThemeVariant` (a value or a `Signal<ThemeVariant>`), and `ComponentSetup.Watch` for following a Token.
- The Environment now holds the Theme as a `Signal<Theme>` (`WithTheme`), so a Theme can be replaced; ticket 37's plain-`Theme` form is gone, and its tests and guide were updated.
- Lookup order: the Variant's own value, the Theme's value for every Variant, the base Theme's value in that Variant, the Token's default. A Variant a Theme does not define reads its base Theme's Variant.
- A Theme resolves every Variant it or a base defines when it is made, so a switch rebuilds no table at all (the ticket allowed one rebuild). A switch writes one Signal and each `Watch` Signal writes only when its value changed; the drawn change is a Box fill, so it needs damage but no layout pass.
- The platform's setting is passed in as the initial value of the Signal; reading it from the operating system is `desktop-integration` 03.
- Tests: `ThemeVariantTests` and `ThemeSwitchingTests`.
