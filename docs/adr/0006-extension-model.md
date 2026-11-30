---
status: accepted
---

# How Extensions are loaded

NativeAOT (ADR-0001) cannot load managed assemblies at runtime, so every C# Extension must be compiled into the app. That rules out the classic .NET plugin model of dropping a DLL into a folder.

## Considered Options

- **Compile-time only**: Extensions are NuGet packages, registered through source generators. Fastest and type-safe; adding an Extension means rebuilding the app.
- **Compile-time plus a WASM sandbox**: same as above, plus runtime Extensions compiled to WASM that talk to the app through a narrow, sandboxed API. Safe for third-party code, but slower and limited to what the API exposes.
- **Compile-time plus native plugins**: runtime Extensions as native libraries with a C ABI. Fast, but unsandboxed and harder to write.

## Decision

Compile-time only for code: Extensions are NuGet packages registered through source generators. What users want to add after an app ships is mostly appearance and generated UI, and those already load at runtime as data: Themes (ADR-0014) and UI Documents (ADR-0013). A WASM sandbox for runtime code is deferred, not rejected; revisit it when a real use case appears, such as user-written bots running inside a chat app.

Note (2026-11-30): the `extensions` spec (`docs/specs/extensions/spec.md`) sets the registration mechanism. An app calls `GooeyApp.CreateBuilder().AddExtension<T>()`, where `T : IExtension` has a `static abstract Register` method emitted by a generator in the Extension's project. Each Extension has an Extension Id that qualifies its names, dependencies are added once each and before their dependents, and duplicate registrations are errors unless replaced explicitly. The WASM sandbox stays deferred, and runtime data stays with the specs that own it (Themes, UI Documents, Gadget packages).
