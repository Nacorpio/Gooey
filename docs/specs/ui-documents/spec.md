# UI Documents: generated UI as data

Status: ready-for-agent

Grilled with the author on 2026-11-28 in two rounds; every recommendation was accepted. This spec builds ADR-0013 on top of the core framework and components specs, and takes over the schema hook for custom types that unitsnet-extension ticket 04 asked for.

## Problem Statement

Gooey's apps talk to LLMs, and an LLM that can only answer in text cannot show a summary card, a form, a chart of results or a gadget. ADR-0013 decided that an LLM builds UI by writing a UI Document checked against a schema generated from the registered Components, but nothing exists yet: no way to mark which Components a model may use, no schema, no parser, no way to bind a document to live data or Commands, no limits, and no way to edit or read back what is on screen. Without these, every app that wants generated UI must invent its own format, and either execute model output or give up NativeAOT.

## Solution

A new `Gooey.Documents` package parses, validates, renders, patches and reads back UI Documents. Components opt in with an attribute, and each host names a Vocabulary: the subset of opted-in Components, Data Sources and Commands its documents may use. `Gooey.Generators` emits a schema piece per Component at build time, and the Vocabulary assembles its schema from those pieces at runtime, so the whole pipeline works under NativeAOT. Documents bind to live data through named Data Sources, keep their own small state, repeat over collections and show parts conditionally, all without expressions. Invalid parts become error placeholders and a structured error list the model can repair from. Documents stream in as the model writes them, change through UI Patches that keep focus and scroll position, and read back in one format shared with the Automation Snapshot, so an LLM reads and writes UI in one language.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. Render | core M2 and track B, components Wave 1 | Vocabulary and schema, the custom-type schema hook, validation and errors, limits, Data Source bindings and formatters, the `state` block, `when`, safe Command bindings, versioning |
| 2. Stream and patch | Stage 1 | The incremental parser, skeletons while nodes arrive, UI Patches that keep focus, selection, scroll position and running Animations |
| 3. Collections | Stage 1, components Wave 2 (List Box) | `repeat` over a Signal Collection, virtualized through List Box |
| 4. Read-back | Stage 2, core M7 (Automation) | Reading the UI back as a UI Document, one format with the Automation Snapshot, rewriting aliases |
| 5. Confirmation | Stage 1, components Wave 3 (Popover) | `ICommandConfirmation` with a Popover at the clicked Element, risky Commands in documents, the overlay opt-in |

Tickets are written for the next stage only, as in the core and components specs.

## User Stories

### Vocabularies and schema

1. As a Component author, I want to opt a Component into UI Documents with one attribute, so that only Components I have checked are offered to models.
2. As an app developer, I want to name a Vocabulary of the Components, Data Sources and Commands my documents may use, so that each place in my app offers a model exactly what it needs.
3. As an app developer, I want each Vocabulary's JSON Schema generated for me, so that a model using structured output can only produce structurally valid documents.
4. As an app developer, I want the schema built at runtime from pieces generated at build time, so that Vocabularies work under NativeAOT without reflection.
5. As an LLM prompt author, I want each Component's and property's XML summary in the schema as its description, so that the model knows what each part is for.
6. As an Extension author, I want to declare the JSON schema of my own property types once, so that both Command parameters and Component properties of that type are described correctly.

### Rendering and errors

7. As an app developer, I want to render a UI Document into a host Element, so that generated UI appears inside my app with my Theme.
8. As a chat app user, I want the valid parts of a partly wrong document to still show, so that one bad node does not blank the whole answer.
9. As an app developer, I want a list of errors with a path and a reason for each, so that I can send it back to the model to repair the document.
10. As an app developer, I want limits on depth, Element count, text length and patches per frame, so that a runaway model cannot freeze my app.
11. As an app developer, I want to change those limits per host, so that a full-screen report can be larger than an inline card.
12. As an app user, I want generated UI to use only the app's Tokens and Style Variants, so that it looks like the rest of the app and cannot imitate a system dialog.

### Data and state

13. As an app developer, I want to expose Signals as named Data Sources, so that a document can show live values such as an unread count.
14. As an app developer, I want each Data Source to declare its Data Source Risk, so that the same rules protect documents and Gadgets.
15. As an app developer, I want bindings to be read-only unless I declare a Data Source writable, so that a document cannot change app state I did not offer.
16. As an LLM prompt author, I want numbers, dates and plurals formatted by named formatters, so that a document shows "3 new messages" without expressions.
17. As an LLM prompt author, I want a `state` block with typed values that controls bind to, so that a generated form keeps what the user enters until a Command uses it.
18. As an LLM prompt author, I want a `when` node bound to a Boolean, so that part of a document shows only when a condition holds.
19. As an app developer, I want to expose a ready-made Boolean when a document needs logic, so that the logic stays in my code and the document stays data.
20. As an LLM prompt author, I want a `repeat` node with an item template over a Signal Collection, so that a document lists any number of items.
21. As an app user, I want long repeated lists to scroll smoothly, so that a generated list of 100,000 items is as fast as a hand-written one.

### Commands

22. As an app developer, I want each Vocabulary to list the Commands its documents may bind, so that a model cannot wire a button to a Command I did not offer.
23. As an LLM prompt author, I want Command arguments to be literals or bindings to state and Data Sources, so that a generated form can submit what the user entered.
24. As an app user, I want a risky Command started from generated UI to ask me first, even when I click it myself, so that a model cannot trick me into a destructive action with a harmless-looking button.
25. As an app developer, I want to replace how that confirmation is shown, through one Strategy shared with the Agent Badge, so that my app confirms risky actions the same way everywhere.

### Streaming and patches

26. As a chat app user, I want generated UI to appear while the model is still writing it, so that I do not stare at an empty space.
27. As a chat app user, I want text in generated UI to grow as it arrives, like Markdown does, so that answers feel live.
28. As a chat app user, I want a skeleton where a node is still arriving, so that the layout does not jump.
29. As an app developer, I want to apply UI Patches that add, replace or remove a node by index or by stable id, so that a model can change one part without regenerating the whole document.
30. As an app user, I want focus, selection, scroll position and running Animations kept when a patch arrives, so that the UI does not reset under my hands.

### Read-back and versioning

31. As an Agent author, I want to read the current UI back as a UI Document, so that my model reads and writes UI in one format.
32. As an Agent author, I want parts not built from the Vocabulary to appear as opaque nodes with role, name and stable id, so that the model still knows they are there and can refer to them.
33. As an app developer, I want stored documents to keep working after a Component or property is renamed, so that saved gadgets and prompts do not break.
34. As an app developer, I want old names accepted with a warning and rewritten when the document is read back, so that stored documents migrate themselves.

### Safety

35. As an app developer, I want overlays such as Dialogs and Menus excluded from generated UI unless I opt in, so that a model cannot cover my app with its own popups.

### Contributors and tests

36. As a contributor, I want generator tests that compare emitted schemas with snapshot files, so that a schema change is always visible in review.
37. As a contributor, I want a fake Data Source, a fake `ICommandConfirmation` and a chunked text feed, so that bindings, confirmation and streaming are tested through public seams.
38. As a contributor, I want Scenarios with dense documents, so that the performance claims are checked in CI.

## Implementation Decisions

### Package

- `Gooey.Documents` holds the parser, validator, renderer, patcher and read-back. It depends on `Gooey` and `Gooey.Components`, without `InternalsVisibleTo`. ADR-0021 gets a note.
- The schema generator lives in `Gooey.Generators`, next to the Command generator.

### Vocabulary and schema

- A Component opts in with an attribute. The generator emits, per opted-in Component, a schema piece covering its public properties, Slots and Style Variants, with XML summaries as descriptions. An opted-in member without XML documentation produces a diagnostic.
- A Vocabulary is a host-named subset of the opted-in Components, plus the Data Sources and Commands its documents may use. Each Vocabulary assembles its own JSON Schema at runtime from the generated pieces; nothing is reflected over. The Vocabulary is the security boundary and the model's whole vocabulary (ADR-0013).
- Densities registered in the app appear in the schema (density spec).
- **The custom-type schema hook** is owned by this spec. An Extension declares, once, a type's JSON schema and how its values are read from and written to JSON without reflection. Both the Command parameter generator (core ticket 07) and the document generator use it. unitsnet-extension ticket 04 is limited to quantities and uses this hook.

### Document format

- JSON. A node has a `type` (a Component name from the Vocabulary), an optional stable `id`, properties, and children in Slots.
- Styling is only through Tokens and Style Variants. There are no expressions, scripts or type names outside the Vocabulary.
- Each document carries a schema version. The generator keeps aliases for renamed Components and properties: old names are accepted with a warning and rewritten when the document is read back.

### Data

- **Data Sources** come from one registry shared with the desktop-gadgets spec and its narrow binding interface (desktop-gadgets ticket 07). A Data Source exposes a Signal under a name and declares its Data Source Risk.
- A binding is `{ "bind": "chat.unreadCount" }`. Bindings are read-only unless the Data Source is declared writable.
- Formatting uses a closed set of formatters: number, date and plural. No expressions.
- **Document state**: a `state` block declares typed values with initial values. Two-way properties, such as a Checkbox's checked state or a Text Box's value, bind to them, and Command arguments can read them.
- **`when`** binds to a Boolean only, with no operators. A host that needs logic exposes a ready-made Boolean as a Data Source.
- **`repeat`** iterates over a Signal Collection with an item template, using `item.*` bindings. Collections are virtualized through List Box, so `repeat` waits for components Wave 2 (Stage 3).

### Commands

- Each Vocabulary lists the Commands its documents may bind. Arguments are literals or bindings.
- Command Risk applies to documents as it does to Agents (ADR-0010), even when the user clicks: invoking a Command that needs confirmation goes through one public `ICommandConfirmation` Strategy, shared with the Agent Badge.
- For documents, the default `ICommandConfirmation` shows a Popover at the clicked Element, which needs components Wave 3. Until Stage 5, a Vocabulary may list only Commands that need no confirmation, and listing any other fails when the Vocabulary is built.

### Errors and limits

- The valid parts of a document render, and an invalid node becomes an error placeholder. The caller gets a structured error list, each error with a JSON path and a reason, worded for a model to act on.
- Default limits: depth 32, 2,000 Elements, 100 KB of text, 64 patches per frame. Each host can change them. Going over a limit stops rendering at that node and reports an error.

### Streaming and patches

- An incremental JSON parser renders a node once its `type` and required properties have arrived. Text properties grow live as their text arrives, like the Markdown View. A node still being parsed shows a placeholder skeleton sized from Tokens.
- UI Patches are a subset of RFC 6902: add, replace and remove. Paths can target a node by index or by its stable `id` (`#summary/children/-`).
- Patching reuses Elements wherever the node keeps its type and position, so focus, selection, scroll position and running Animations survive.

### Read-back

- Subtrees built from Components in the Vocabulary read back as a UI Document. Everything else appears as opaque nodes with role, name and stable id from the Automation Tree.
- The Automation Snapshot and the read-back become one format (ADR-0008, ADR-0013).

### Overlays

- Overlays (Dialog, Menu, Popover and the rest of components Wave 3) are not allowed in a Vocabulary by default. A Vocabulary includes them only through an explicit opt-in, and an analyzer warns at the opt-in.

### Glossary

- `CONTEXT.md` gains **Vocabulary** and **Data Source**. Data Source Risk already exists and is widened from Gadgets to any binding.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what an app, user, model or Agent can observe**: what is drawn, the Automation Tree, the error list, which Command runs, and allocations. It never reaches into parser or renderer internals.
- **The headless window in `Gooey.Testing` is the main seam**, as in the core and components specs. Fakes are passed only through public Strategies; there are no test-only hooks.
- **Generator tests** compare each emitted schema piece and each assembled Vocabulary schema with snapshot files.
- **A fake Data Source** writes values and checks that bound properties follow, that read-only bindings reject writes, and that Data Source Risk is enforced.
- **A fake `ICommandConfirmation`** records requests and answers them, so tests check that risky Commands ask and safe Commands do not.
- **A chunked text feed** delivers a document a few bytes at a time, to test streaming, skeletons and live text growth (Stage 2).
- **Error tests** feed malformed, unknown and over-limit documents and assert on the placeholders and the error list.
- **Scenarios** (ADR-0012): a dense document of 2,000 Elements, a `repeat` over 100,000 items scrolled at 0 bytes allocated per frame (Stage 3), and 64 patches per frame within budget (Stage 2).
- **Fuzzing**: the parser and patcher are fuzzed in CI with random and truncated input.
- **Prior art**: the Command parameter schema tests (core ticket 07), the Markdown View's streaming tests, and the desktop-gadgets data source registry tests.

## Out of Scope

- Expressions, scripts or any code in documents.
- Formats other than JSON (XAML-like markup, HTML), as decided in ADR-0013.
- Gadgets as data (UI Document, Theme and manifest): the desktop-gadgets spec.
- Classifying generated documents before they are shown: the system-one spec.
- Exporting the Property Grid as a UI Document: the developer-tools spec.
- Requesting documents from a model: the ai-providers spec (ticket 05, structured output).

## Further Notes

- Stage 1 is ticketed first; later stages are ticketed when they become next.
- Users of this spec: desktop-gadgets (gadgets as data), density (Densities in the schema), ai-providers 05 (structured output), system-one (classifying documents), developer-tools (exporting the Property Grid as a UI Document).
- `docs/humans/08-automation-and-agents.md` and `docs/humans/09-extending-gooey.md` describe UI Documents and are updated in the same change as the first Stage 1 code.
