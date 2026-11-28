# 01: Gooey.Components package and the Gooey Theme Tokens

Status: ready-for-agent
Type: task
Blocked by: core-framework M5 (Styling)

**What to build:** the `Gooey.Components` package and the Gooey Theme every built-in Component is styled by, so that later tickets only add Components.

- [ ] `Gooey.Components` depends on `Gooey` and has no `InternalsVisibleTo`; it builds, packs and passes the NativeAOT smoke app.
- [ ] A string-backed `StyleVariant` struct names Style Variants; Components can expose well-known values as static members, and Themes and Extensions can define more.
- [ ] The Gooey Theme defines the full Token set: color roles, a spacing scale per Density, radii, a type ramp, elevation and Motion Tokens, in a neutral, dense direction (muted surfaces, one accent, thin borders, small radii, strong focus rings).
- [ ] Light, dark and high-contrast Theme Variants load and pass ADR-0014 validation, including the contrast check for every text and background pair.
- [ ] A custom Theme that inherits from the Gooey Theme and overrides one Token restyles only what reads that Token.
- [ ] Token names and types are documented with XML docs, since they are a public contract.
