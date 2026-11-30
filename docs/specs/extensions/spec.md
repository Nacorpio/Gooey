# Extensions: composing compiled Extensions into an app

Status: ready-for-agent

Grilled with the author on 2026-11-30 in two rounds; every recommendation was accepted. This spec turns ADR-0006 into tickets: code Extensions are NuGet packages compiled into the app and registered through source generators. It builds on the core framework spec (the Command registry, Key Bindings and the Environment) and is the registration path that the unitsnet-extension package, `Gooey.Components`, `Gooey.Documents` and every later package use.

## Problem Statement

ADR-0006 decided that, under NativeAOT, Extensions are compiled into the app and registered by source generators, but nothing says how. There is no app builder, no registry an Extension can add to, no way for one Extension to depend on another, no rule for two Extensions that register the same Command, and no way to see which Extension contributed what. Without these, every package invents its own static setup method, apps call them in an order that only works by accident, name clashes override each other silently, and the built-in packages reach into core internals that third-party Extensions cannot use, so the claim that every module can be overridden (ADR-0004) goes untested.

## Solution

An app is composed with `GooeyApp.CreateBuilder()`, `AddExtension<T>()` for each Extension it uses, and `Build()`. An Extension is a type implementing `IExtension`, whose `static abstract void Register(ExtensionContext context)` is emitted by a generator in the Extension's own project from its attributed items, followed by an optional hand-written `Configure` partial. `ExtensionContext` holds one typed registry per contribution point, and each registry is also that module's public override seam. Every Extension has an Extension Id that qualifies its Command ids and UI Document type names. Dependencies are added automatically, once each and before the Extensions that need them. A duplicate registration is an error at build time or at startup, and an explicit `Replace` overrides on purpose. Every registry entry records which Extension contributed it. The built-in packages register the same way, through the public API only.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. Compose | core track B (tickets 06 to 08) | The app builder, `IExtension` and `ExtensionContext` with the Command and Key Binding registries, the `Register` generator, Extension Ids, dependencies, conflicts and `Replace`, analyzers, typed options, provenance, a startup Scenario |
| 2. Environment and Components | Stage 1, core M2, components Wave 1 | Registries read from the Environment, `Gooey.Components` registered as an Extension, Behavior and Style registries |
| 3. Remaining contribution points | Stage 1 and each owning spec | Data Sources and formatters (ui-documents, desktop-gadgets), the custom-type schema hook (ui-documents 04), animatable types (unitsnet-extension 03), Themes and Densities (ADR-0014, density spec), each added to `ExtensionContext` when its owning spec lands |

Tickets are written for Stage 1 only.

## User Stories

### Composing an app

1. As an app developer, I want to add an Extension with one call on the app builder, so that I can see every Extension my app uses in one place.
2. As an app developer, I want a package I reference but do not add to cost nothing, so that trimming removes it from my published app.
3. As an app developer, I want to configure an Extension with a typed options record, so that a wrong option is a compile error and not a runtime surprise.
4. As an app developer, I want an Extension's dependencies added for me, once each and in the right order, so that I do not have to know how a package is built inside.
5. As an app developer, I want adding the same Extension twice to do nothing, so that two Extensions that share a dependency do not register it twice.

### Writing an Extension

6. As an Extension author, I want my `Register` method generated from my attributed Commands, Components and Data Sources, so that I do not keep a registration list in step by hand.
7. As an Extension author, I want to add registrations the generator cannot see in a `Configure` partial, so that unusual contributions still have a place.
8. As an Extension author, I want to declare a dependency on another Extension with an attribute, so that it is registered before mine.
9. As an Extension author, I want my Commands and UI Document types qualified with my Extension Id, so that my names never clash with another package's.
10. As an Extension author, I want to use only public Gooey APIs, as the built-in packages do, so that anything the built-in packages can do, I can do too.

### Conflicts and overriding

11. As an app developer, I want a duplicate Command id, Component name or Token to be an error, so that one package never silently replaces another's behavior.
12. As an app developer, I want duplicates between referenced Extensions reported at build time, so that I see them before I run the app.
13. As an app developer, I want to replace a registered Command or Component on purpose with an explicit call, so that overriding a module is possible and visible in my code.
14. As an app developer, I want a conflict error to name both Extensions, so that I know which packages to look at.
15. As an Extension author, I want a dependency cycle to be a build error, so that registration order is always well defined.

### Provenance and tools

16. As a developer tools user, I want to see the loaded Extensions in order and what each contributed, so that I can explain where a Command or Component came from.
17. As an Element Reviewer user, I want each Component to show the Extension that registered it, so that I know which package to file a problem against.

### Performance

18. As an app user, I want an app with many Extensions to start as fast as one without, so that Extensions never cost startup time.
19. As an app developer, I want `Register` to only record registrations, with costly objects created lazily, so that unused contributions cost nothing.

### Contributors and tests

20. As a contributor, I want generator snapshot tests of the emitted `Register`, so that a change in generated code is visible in review.
21. As a contributor, I want analyzer tests for duplicates, cycles and `InternalsVisibleTo`, so that each rule is checked from real compilations.
22. As a contributor, I want a startup Scenario with 20 Extensions, so that the startup claim is checked in CI.

## Implementation Decisions

### Package

- `IExtension`, `ExtensionContext` and the app builder live in core `Gooey`, next to the Command registry. The `Register` generator and the Extension analyzers live in `Gooey.Generators`. ADR-0021 gets a note.
- Built-in packages (`Gooey.Components`, `Gooey.Documents` and the rest) are Extensions added through `AddExtension`, like any third-party package. An analyzer forbids `InternalsVisibleTo` from core into any Extension (ADR-0004).

### App builder

- `GooeyApp.CreateBuilder()` returns a builder with `AddExtension<T>()` and `Build()`. The builder is minimal: Extensions and their options only. Other specs add their own settings to it when they need them.
- Registries belong to the app, not to a Window. In Stage 2 they are read from the Environment (core M2).

### IExtension and the generator

- `IExtension` has `static abstract void Register(ExtensionContext context)`. The call is not virtual and needs no instance, so it is safe under NativeAOT and trimming.
- The generator in an Extension's project collects the attributed items in that assembly (`[Command]` methods, Components opted into UI Documents, Data Sources and `[DependsOn(typeof(B))]` dependencies) and emits `Register`. The author may write `static partial void Configure(ExtensionContext context)`, which the generated `Register` calls last.
- `Register` only records registrations: no I/O, no thread work, and costly objects are created through lazy factories. There is no unloading, since everything is compiled in.

### Contribution points

- `ExtensionContext` holds one typed registry per contribution point. Stage 1 has Commands and Key Bindings. Later stages add Components, Behaviors, Styles and Style Variants, Themes and Densities, Data Sources, formatters, custom-type schemas and animatable types.
- The spec that owns each registry also owns its rules. This spec owns `ExtensionContext`, ordering, conflicts and provenance.
- Each registry is that module's public override seam (ADR-0004).

### Extension Ids

- Every Extension has a stable Extension Id, such as `unitsnet`. Command ids and UI Document type names it contributes are qualified with it: `unitsnet.convert`, `unitsnet.QuantityInput`. A Vocabulary can give them short aliases (ui-documents spec).
- Built-in names stay unqualified.

### Dependencies and order

- NuGet brings a dependency's package in. A dependent Extension's generated `Register` adds its dependencies first, and adding an Extension that is already added does nothing.
- Registration order is the order of `AddExtension` calls, with each Extension's dependencies placed before it. A dependency cycle is a build error.

### Conflicts

- Registering the same Command id, Component name or Token twice is an error. An analyzer reports it at build time when it can see both Extensions; otherwise `Build()` fails with a message that names both Extensions.
- Overriding on purpose uses an explicit `Replace(...)` on the registry.

### Options

- An Extension's options are a typed record: `AddExtension<T>(o => o with { ... })`. An Extension without options takes none.

### Provenance

- Every registry entry records the Extension Id that contributed or replaced it. The app exposes the ordered list of loaded Extensions.
- Developer tools and the Element Reviewer read it. It is read-only and costs nothing per frame.

### Glossary and ADRs

- `CONTEXT.md` gains **Extension Id**, and **Extension** is widened to Data Sources, Key Bindings and formatters.
- ADR-0006 gets a note with the registration mechanism. The WASM sandbox stays deferred.
- `docs/humans/09-extending-gooey.md` gets its Extensions section rewritten in the same change as the first Stage 1 code.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what an app or user can observe**: which Commands and Key Bindings exist, which one runs, the provenance list, the error message, and startup time. It never reaches into the builder's internals.
- **Fake Extensions** live in the test project and use only the public API, like a third-party package would.
- **The headless window in `Gooey.Testing`** invokes contributed Commands and Key Bindings. Fakes are passed only through public Strategies; there are no test-only hooks.
- **Generator tests** compare the emitted `Register` with snapshot files.
- **Analyzer tests** compile small in-memory projects and assert on the diagnostics for duplicates, cycles and `InternalsVisibleTo`.
- **A startup Scenario** (ADR-0012) composes an app of 20 Extensions and must stay within the cold-start budget of core ticket 14.
- **Prior art**: the Command generator tests (core tickets 06 and 07) and the Key Binding tests (core ticket 08).

## Out of Scope

- Loading code at runtime: a WASM sandbox or native plugins stay deferred (ADR-0006).
- One general bundle format for runtime data. Gadget packages belong to the desktop-gadgets spec, and Themes and Densities load as JSON (ADR-0014, density spec). A general bundle waits for a second user.
- The rules of each registry: they belong to the spec that owns it.

## Further Notes

- Stage 1 is ticketed first; later stages are ticketed when they become next.
- Users of this spec: unitsnet-extension (the first third-party-style package), components and ui-documents (built-in packages registered as Extensions), developer-tools and element-reviewer (provenance), ai-providers (providers registered like Extensions).
