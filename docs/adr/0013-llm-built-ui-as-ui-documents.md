---
status: accepted
---

# LLMs build UI as UI Documents checked against a generated schema

An LLM builds or changes an interface by producing a UI Document: JSON that describes a tree of Components with their properties, Slots, Style Variants and Command bindings. A source generator turns the registered Components' public properties, Slots and XML documentation into a JSON Schema, so a model using structured outputs or constrained decoding can only produce structurally valid documents, and the XML summaries become the descriptions the model reads. Generating C# was rejected because it needs a compiler at runtime, which NativeAOT forbids, and would mean executing model output. XAML-like markup was rejected as verbose and unsupported by constrained decoding, and HTML because it suggests web semantics Gooey does not have.

## Rules

- **Data, never code.** A UI Document cannot contain expressions, scripts or type names outside the registry.
- **Only registered Components.** The app decides which Components an LLM may use; the registry is both the security boundary and the model's vocabulary, and a small, well-documented set gives better results than a large one.
- **Command Risk still applies.** A Command bound in a UI Document needs the same confirmation as when an Agent invokes it (ADR-0008, ADR-0010).
- **Styling only through Tokens and Style Variants**, so generated UI matches the app's Theme and cannot imitate system dialogs.
- **Limits** on depth, number of Elements and text length, so a runaway model cannot freeze the app.
- **Streamed.** A partial document renders as it arrives.
- **Edited with UI Patches** (add, replace or remove at a path) instead of regenerating, so focus, selection, scroll position and running Animations are kept.
- **Symmetric with Automation Snapshots.** The current UI can be read back in the same format, so an LLM reads and writes UI in one language.

## Consequences

- Component authors must keep public properties and XML docs meaningful to an LLM; they are part of the generated schema.
- Renaming a Component or one of its properties breaks stored UI Documents and prompts, like renaming a Command; both need a deprecation path.
- Custom property types (for example from an Extension) need a way to contribute their own schema, the same hook that Command parameters need.
