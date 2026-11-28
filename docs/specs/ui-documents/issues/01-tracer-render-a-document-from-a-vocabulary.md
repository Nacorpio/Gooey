# 01: Tracer: render a document from a Vocabulary

Status: ready-for-agent
Type: task
Blocked by: core-framework M2 (Function Components) and track B (Commands, source generator), components 07 (Label) and 08 (Stack)

**What to build:** the thinnest path from an opted-in Component to a rendered UI Document: attribute, generated schema piece, Vocabulary, parse, render.

- [ ] `Gooey.Documents` depends on `Gooey` and `Gooey.Components`, without `InternalsVisibleTo`.
- [ ] Components opt into UI Documents with an attribute; Label and Stack opt in.
- [ ] `Gooey.Generators` emits a schema piece per opted-in Component, covering its public properties, Slots and Style Variants, with XML summaries as descriptions. An opted-in member without XML documentation produces a diagnostic.
- [ ] A host builds a named Vocabulary from opted-in Components, and the Vocabulary assembles its JSON Schema at runtime from the generated pieces, with no reflection.
- [ ] A document of a Stack with Label children, each node with a `type`, an optional `id`, properties and Slot children, renders in the `Gooey.Testing` headless window with the host's Theme.
- [ ] A Component outside the Vocabulary is not accepted.
- [ ] The NativeAOT smoke app renders the same document.
- [ ] Generator tests compare the schema pieces and the assembled Vocabulary schema with snapshot files.
