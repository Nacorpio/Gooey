---
status: accepted
---

# C# on .NET 11 with NativeAOT, not Rust

Gooey is written in C# on .NET 11 and published with NativeAOT. Rust was the main alternative: it has no garbage collector, strong UI building blocks (winit, wgpu, vello, AccessKit) and a C ABI that other languages can bind to. We chose C# because it is the author's strongest language, which gets a working framework into internal use much sooner, and because the intended users are .NET developers. We accept that frame-time stability depends on discipline (zero allocations per frame, see ADR-0005) instead of on the language.

## Consequences

- NativeAOT forbids runtime reflection and runtime code generation, so bindings, styles and registration use source generators. See ADR-0006 for the effect on Extensions.
- .NET 11 is an STS release, supported until about November 2028. Plan to move to .NET 12 (LTS, November 2027) before the public release, and consider multi-targeting the LTS release so users are not forced onto STS.
- C# 15 union types and closed hierarchies are available for Input Events and Element kinds.
