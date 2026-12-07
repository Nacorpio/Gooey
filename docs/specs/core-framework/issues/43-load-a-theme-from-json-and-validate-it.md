# 43: Load a Theme from JSON and validate it

Status: resolved
Type: task
Blocked by: 38

**What to build:** a Theme is a JSON document that apps, Extensions, users and LLMs can write, checked on load, and loading works under NativeAOT (ADR-0014, ADR-0006).

- [x] A JSON Theme names its base Theme and its Token values per Theme Variant, and loads into the same data as a Theme built in code.
- [x] A JSON schema is generated from the Token registry, and a Token added to the registry appears in it.
- [x] Unknown Tokens, values of the wrong type and text and background Token pairs below WCAG minimum contrast (`Contrast.Wcag`) are reported with messages that name the Token.
- [x] An invalid Theme falls back to its base Theme and never breaks the app.
- [x] Loading uses source-generated or hand-written parsing, with no reflection, and passes the NativeAOT smoke app without warnings.
- [x] The styling guide shows a JSON Theme and its validation messages.

## Comments

Resolved. `ThemeLoader` reads a JSON Theme by hand (`JsonDocument`, no reflection) and reports every problem with the Token name; an invalid file gives the base Theme. `ThemeSchema.Generate` builds the schema from the registry. Contrast pairs are declared with `TokenRegistry.RequireContrast` and judged in light, dark, high contrast and the named Variants, only where the file changes a color. Token value types are read by `IThemeValueConverter`s (a public seam). The smoke app loads a valid and an invalid Theme and the schema; the Windows NativeAOT publish runs in CI.
