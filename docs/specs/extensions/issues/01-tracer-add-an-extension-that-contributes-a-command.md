# 01: Tracer: add an Extension that contributes a Command

Status: ready-for-agent
Type: task
Blocked by: core-framework 06 (declare and invoke a Command), core-framework 11 (headless windows in CI)

**What to build:** the thinnest path from an Extension package to a Command an app can invoke: app builder, `IExtension`, generated `Register`, `ExtensionContext`, Command registry.

- [ ] Core `Gooey` has `GooeyApp.CreateBuilder()`, `AddExtension<T>()` and `Build()`. The builder holds only Extensions and their options.
- [ ] `IExtension` declares `static abstract void Register(ExtensionContext context)`, and `ExtensionContext` exposes the Command registry.
- [ ] A generator in `Gooey.Generators` emits `Register` for an Extension from its `[Command]` methods, then calls an optional `static partial void Configure(ExtensionContext context)` last.
- [ ] A fake Extension in the test project, using only public APIs, contributes one Command, and the `Gooey.Testing` headless window invokes it.
- [ ] A package that is referenced but never added contributes nothing, and the NativeAOT smoke app trims it.
- [ ] Generator tests compare the emitted `Register` with snapshot files.
- [ ] The Extensions section of `docs/humans/09-extending-gooey.md` is rewritten with the builder, `IExtension` and a code example.
