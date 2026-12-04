# 18: Bind Signals to Element properties at compile time

Status: resolved
Type: task
Blocked by: 16

**What to build:** an app developer binds a Signal to a property of an Element, such as the content of a Text or the fill of a Box, and writing the Signal updates only that Element. The binding code is produced by a source generator, so it works under NativeAOT without reflection (ADR-0017).

- [x] Signals bind to the properties of the built-in primitives through generated code, and a binding applies the current value when the Component is mounted.
- [x] The generator also works for Element properties that an app or Extension declares itself, through public API only.
- [x] A write updates only the Elements bound to that Signal; no Component runs again and nothing is diffed.
- [x] A write of an equal value presents no frame; several writes before a frame present one frame with the last value.
- [x] A write from another thread takes effect at the next frame boundary.
- [x] A binding ends when its Component is unmounted.
- [x] The generator reports a diagnostic with a location for each declaration it cannot bind; generator tests cover the generated output and each diagnostic.
- [x] A headless test asserts on the Frame Timeline and the Invalidation Causes after a write.
- [x] The NativeAOT smoke app binds a Signal and CI runs it.
- [x] The guide on state and Signals in `docs/humans/` shows the API as built.

## Comments

- Public API: `[SignalBindable]`, the generated `Bind<Property>(Signal<T>)` methods (`BindBounds`, `BindFill`, `BindCornerRadius`, `BindContent`, `BindFont`, `BindColor`, `BindOrigin`), and `Element.Bind` for anything that is no property. Each returns an `IDisposable`.
- An app or Extension "Element property" is a property of its own handle type that converts implicitly to `Element`. Extension-block properties are rejected with `GOOEY0103`; bind those with `Element.Bind`.
- The Element store owns Bindings, because a Signal holds its targets weakly.
- A write queued from another thread now requests a frame, so an idle window applies it.
- A Binding that throws while the Frame Queue drains (for example a negative corner radius) loses the rest of that drain, as any throwing subscriber already does.
