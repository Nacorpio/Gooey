---
status: proposed
---

# Behaviors are separate from Visuals

Every Component is split into Behaviors (interaction state, input, accessibility semantics) and a Visual (appearance per state). A Behavior never draws and a Visual never handles input. This is the headless-component model of React Aria and Radix, chosen because every Element must be customizable both visually and behaviorally: users can replace either half without subclassing or rewriting the other. Built-in Components use only public APIs, so third-party Components can match them.

## Consequences

- Accessibility comes from Behaviors, so a fully restyled Button is still announced as a button.
- Customization is layered from cheapest to deepest: Tokens, Styles per Part, Slots, custom drawing, added or replaced Behaviors, Interceptors, and new Components built from the same primitives.
