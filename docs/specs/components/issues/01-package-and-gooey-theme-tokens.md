# 01: Gooey.Components package and the Gooey Theme Tokens

Status: resolved
Type: task
Blocked by: core-framework M5 (Styling), which is done

**What to build:** the `Gooey.Components` package and the Gooey Theme every built-in Component is styled by, so that later tickets only add Components.

- [x] `Gooey.Components` depends on `Gooey` and has no `InternalsVisibleTo`; it builds, packs and passes the NativeAOT smoke app.
- [x] A string-backed `StyleVariant` struct names Style Variants; Components can expose well-known values as static members, and Themes and Extensions can define more.
- [x] The Gooey Theme defines the full Token set: color roles, a spacing scale per Density, radii, a type ramp, elevation and Motion Tokens, in a neutral, dense direction (muted surfaces, one accent, thin borders, small radii, strong focus rings).
- [x] Light, dark and high-contrast Theme Variants load and pass ADR-0014 validation, including the contrast check for every text and background pair.
- [x] A custom Theme that inherits from the Gooey Theme and overrides one Token restyles only what reads that Token.
- [x] Token names and types are documented with XML docs, since they are a public contract.

## Comments

Resolved.

- **Package:** `Gooey.Components` already existed with the Undo Stack and the Color Picker model. The core grants no `InternalsVisibleTo` to it (a test checks this), it packs, and the NativeAOT smoke app now references it and loads the Gooey Theme.
- **Style Variants:** `StyleVariant` is in the core since ticket 41. A Component exposes its well-known Variants as static members of its own type, such as `ButtonVariants.Danger` in ticket 02. No type is added here.
- **Tokens:** `GooeyTokens` declares 66 Tokens in the registry it owns: 27 color roles, a spacing scale `space.0` to `space.8`, five sizes, five radii, a type ramp of seven fonts (including the icon font), three elevations and three motion durations.
- **Theme:** `GooeyTheme` loads `GooeyTheme.json` with `ThemeLoader`, so it passes ADR-0014 validation. Registry contrast pairs cover text, muted text, text on accent and danger, link and status text, focus ring (3:1) and control borders (3:1). Writing the palette, the validation caught two failing pairs, which a script and a test now hold across light, dark and high contrast.
- **Density:** the spacing scale and control heights are the normal Density values. Per-Density values, and the scale that applies them, belong to `density/01`, which owns the Density mechanism; defining multipliers here would have no Density to apply them. The hit target minimum is a Token (`size.hit-target-minimum`, 24 px) so that Density can leave it alone.
- **Motion:** only durations exist, since easings and Springs need the Animation milestone (M6). They are added as Tokens then.
- **Not built:** no Component yet; the first is the Button in ticket 02.
