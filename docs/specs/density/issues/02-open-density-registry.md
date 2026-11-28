# 02: Open Density registry

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** apps, Extensions and Themes register Densities of their own, such as "ultra compact" for data grids or "presentation" for screen sharing, and every Theme works with them, including Themes written before they existed.

- [ ] A Density is data: a stable name, a display name, the Density it is based on, and a scale for the base's spacing Tokens or explicit Token overrides.
- [ ] Registering a Density makes it available everywhere a built-in one is.
- [ ] A Theme that does not know a custom Density resolves it through that Density's base and scale.
- [ ] Unknown Tokens, values below the accessibility minimums, and cycles in the base chain are reported by name on registration, and an invalid Density falls back to its base.
- [ ] Tests cover registration, resolution through a chain of bases, each validation error, and a Theme that predates the custom Density.
