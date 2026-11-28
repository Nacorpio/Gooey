# Density: compact, normal and roomy spacing chosen by the user

Requested by the author on 2026-11-28: "The user should be able to configure spacing of elements (e.g. roomy, compact, normal)."

## What

**Density** is a setting, chosen by the end user, that makes the whole app or one subtree more compact or more spacious: compact, normal (the default) or roomy. It changes spacing and the sizes derived from it (padding, gaps, row heights, control heights) and leaves text size alone, which is a separate accessibility setting. Scaling everything, text included, is UI Scale (`docs/specs/ui-scale/spec.md`).

It serves the density principle in `AGENTS.md` directly: power users who want more information on screen choose compact, and nothing else in the app has to change.

## Design

- **Density is an axis of the Theme, next to Theme Variants.** A Theme defines its spacing Tokens per Density, either as explicit values or as a multiplier on the normal values (for example 0.75, 1.0 and 1.25). Light, dark and high contrast combine freely with any Density (ADR-0014).
- **Components declare which metrics follow Density.** Padding, gaps and row heights do; borders, focus rings and icon sizes usually do not. Components read spacing only through Tokens, so a Component that follows the rules gets Density for free.
- **Minimums still hold.** Compact never shrinks hit targets or focus indicators below the accessibility minimum, and touch input can raise the effective Density automatically.
- **Scoped like Themes.** Density can be set for the whole app or for a subtree, for example a compact message list inside a normal-density window.
- **No per-frame cost.** Changing Density is a state change: Style tables are rebuilt once and layout runs once (ADR-0005). An Animation can smooth the change (ADR-0009).
- **User-facing and persisted.** Apps get a ready-made setting (a Command, `view.density`, and a small picker Component) and the choice is stored per user; Agents can change it like any other Command (ADR-0010).
- **Reviewed.** The Element Reviewer shows every Component at every Density (`docs/specs/element-reviewer/spec.md`, feature 3).

## New Densities can be added (decided 2026-11-28)

The author asked that new spacing configurations can be added, for extensibility. So Density is an **open registry, not a fixed enum**: compact, normal and roomy are the three built-in entries, and apps, Extensions, Themes and end users can register more, for example "ultra compact" for data grids, "touch" for tablets, or "presentation" for screen sharing.

- **A Density is data**: a stable name, a display name, the Density it is based on, and either a scale for the base Density's spacing Tokens or explicit Token values that override some of them. Because it is data, a Density can also be defined in a Theme's JSON and loaded at runtime, even under NativeAOT (ADR-0006, ADR-0014).
- **Fallback through the base.** A Theme that does not know a custom Density resolves it through that Density's base and scale, so every Theme works with every registered Density, and a custom Density never breaks a Theme that predates it.
- **Validated on registration.** Unknown Tokens, values below the accessibility minimums and cycles in the base chain are reported by name, and an invalid Density falls back to its base, like an invalid Theme.
- **Discoverable.** The Density picker and the `view.density` Command list every registered Density, and the UI Document schema (ADR-0013) includes them, so Agents and LLMs see the same set.
- **Names are public contract.** Like Token and Command names, a Density's name is stored in user settings, so renaming one needs a deprecation path (ADR-0023).

## Planned API sketch

```csharp
// Planned API.
app.Environment.Set(Density.Compact);

// A subtree with its own Density.
Scope.Create(new() { Density = Density.Roomy, Children = [settingsPanel] });

// A new Density, based on a built-in one.
var ultraCompact = Densities.Register(new DensityDefinition("ultra-compact", "Ultra compact")
{
    BasedOn = Density.Compact,
    Scale = 0.6,
    Overrides = { ["size.row"] = 18 },
});

// A Theme that tunes spacing per Density, including a custom one.
var theme = Theme.FromBase(Themes.Default) with
{
    Density = { [Density.Compact] = 0.7, [Density.Roomy] = 1.3, [ultraCompact] = 0.55 },
};
```

```json
{
  "densities": [
    { "name": "presentation", "displayName": "Presentation", "basedOn": "roomy", "scale": 1.5 }
  ]
}
```

## Tickets and what comes later (2026-11-28)

Ticketed under `issues/`: built-in Densities for the app or a subtree, the open registry, Densities in Theme JSON, the `view.density` Command with per-user persistence, the picker Component, and animated changes.

Ticketed when they become next: touch input raising the effective Density (after pen and touch input in Desktop Integration), and Densities in the UI Document schema (after ui-documents Stage 1, `docs/specs/ui-documents/spec.md`). The Element Reviewer's view of every Component at every Density belongs to `docs/specs/element-reviewer/issues/03-one-at-a-time-dimensions.md`.

## Open questions

- Should line height (not font size) follow Density too, as in some editors?
- May an end user create a Density from the settings UI, or only pick from those an app or Theme provides?

## Further Notes

- The settings store is `ISettingsStore` from the settings-and-preferences spec (`docs/specs/settings-and-preferences/spec.md`), with its scopes, policy locks and migration. Settings and preferences ticket 06 moves the chosen Density onto the settings model.
