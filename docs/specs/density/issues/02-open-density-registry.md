# 02: Open Density registry

Status: resolved
Type: task
Blocked by: 01

**What to build:** apps, Extensions and Themes register Densities of their own, such as "ultra compact" for data grids or "presentation" for screen sharing, and every Theme works with them, including Themes written before they existed.

- [x] A Density is data: a stable name, a display name, the Density it is based on, and a scale for the base's spacing Tokens or explicit Token overrides.
- [x] Registering a Density makes it available everywhere a built-in one is.
- [x] A Theme that does not know a custom Density resolves it through that Density's base and scale.
- [x] Unknown Tokens, values below the accessibility minimums, and cycles in the base chain are reported by name on registration, and an invalid Density falls back to its base.
- [x] Tests cover registration, resolution through a chain of bases, each validation error, and a Theme that predates the custom Density.

## Implementation notes

- The registry is `TokenRegistry.Densities` (`DensityRegistry`), so a Density is validated against the Tokens it names. `Register` returns a `DensityRegistration` with `IsValid` and one message per problem, the same shape as `ThemeLoadResult`, and never throws for a bad definition.
- An invalid Density is still registered and resolves as its base; when its base loops back it resolves as normal. A base may be registered later, and a base that is never registered resolves as normal.
- `Theme.Get` and `Theme.GetDensityScale` resolve in this order: a Theme's explicit value for the Density, the Density's own value, a multiplier a Theme sets for the Density, then the base's value times the scale.
- Not done: loading Densities from Theme JSON (ticket 03) and listing them in the `view.density` Command and the picker (tickets 04 and 05).
