---
status: accepted
---

# Developers write UI as C# function Components

Developers build UI in C#: a Component is a function, written as a static method or a record, that takes a props record, runs once, builds Elements and subscribes them to Signals (ADR-0017). Values that many Components need, such as the Theme, services and the Command registry, are read from the Environment instead of being passed through every layer. This keeps the developer experience of React (props, children, composition, and React's context as the Environment) without React's re-rendering. There is no markup language: UI written in C# is type-checked, can be refactored with the IDE, works under NativeAOT and supports .NET Hot Reload, and a markup language would be a large project of its own (tooling, IDE support, error messages) that competes with C#.

## Consequences

- JSON UI Documents (ADR-0013) remain a data format for LLMs and data-driven screens. Developers may use them but are not pushed toward them.
- Class-based Components with lifecycle methods, as in WPF and Avalonia, are not offered; a Component's setup and cleanup are expressed with Signals and effects.
- The Environment is scoped: a subtree can provide its own values, for example its own Theme (ADR-0014).
