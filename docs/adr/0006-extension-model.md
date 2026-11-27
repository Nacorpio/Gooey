---
status: proposed
---

# How Extensions are loaded

NativeAOT (ADR-0001) cannot load managed assemblies at runtime, so every C# Extension must be compiled into the app. That rules out the classic .NET plugin model of dropping a DLL into a folder.

## Considered Options

- **Compile-time only**: Extensions are NuGet packages, registered through source generators. Fastest and type-safe; adding an Extension means rebuilding the app.
- **Compile-time plus a WASM sandbox**: same as above, plus runtime Extensions compiled to WASM that talk to the app through a narrow, sandboxed API. Safe for third-party code, but slower and limited to what the API exposes.
- **Compile-time plus native plugins**: runtime Extensions as native libraries with a C ABI. Fast, but unsandboxed and harder to write.

## Decision

TODO(human)
