---
status: proposed
---

# Custom Themes are data that can be loaded at runtime

A Theme is a JSON document of Token values, checked against a schema generated from the Token registry, so apps, Extensions, end users and LLMs can all create Themes. Because a Theme is data, an app can load a Theme the user installs after the app has shipped, even under NativeAOT, where runtime code plugins are not possible (ADR-0006). Themes written in C# were rejected as the only format: they would need a rebuild for every change and rule out user-installed Themes. C# can still build a Theme in code, but it produces the same data.

## Rules

- **Inheritance.** A Theme names a base Theme and overrides only some Tokens. A Token added in a later Gooey version takes the base value in every existing custom Theme instead of breaking it.
- **Variants.** One Theme can define light, dark and high-contrast Theme Variants. The operating system's setting picks one by default, and the user can override it.
- **Scope.** A Theme applies to the whole app or to one subtree, for example a game HUD styled differently from its menus.
- **Tokens only.** A Theme sets Token values and nothing else. It cannot change Behaviors or add Elements, so a Theme cannot change what the app does.
- **Validation on load.** Unknown Tokens, values of the wrong type, and text and background pairs below the WCAG minimum contrast are reported with messages that name the Token. An invalid Theme falls back to its base Theme and never breaks the app.
- **Hot reload in development.** Saving a Theme file restyles the running app without a restart.

## Consequences

- Token names and value types are a public contract, like Command and Component names: renaming a Token breaks custom Themes and needs a deprecation path.
- Applying a Theme happens on a state change, never per frame (ADR-0005): resolved Token values are flattened into Style tables once.
- The schema lets an LLM generate a Theme from a description, within the same validation as any other Theme.
