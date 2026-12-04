# 18: Bind Signals to Element properties at compile time

Status: ready-for-agent
Type: task
Blocked by: 16

**What to build:** an app developer binds a Signal to a property of an Element, such as the content of a Text or the fill of a Box, and writing the Signal updates only that Element. The binding code is produced by a source generator, so it works under NativeAOT without reflection (ADR-0017).

- [ ] Signals bind to the properties of the built-in primitives through generated code, and a binding applies the current value when the Component is mounted.
- [ ] The generator also works for Element properties that an app or Extension declares itself, through public API only.
- [ ] A write updates only the Elements bound to that Signal; no Component runs again and nothing is diffed.
- [ ] A write of an equal value presents no frame; several writes before a frame present one frame with the last value.
- [ ] A write from another thread takes effect at the next frame boundary.
- [ ] A binding ends when its Component is unmounted.
- [ ] The generator reports a diagnostic with a location for each declaration it cannot bind; generator tests cover the generated output and each diagnostic.
- [ ] A headless test asserts on the Frame Timeline and the Invalidation Causes after a write.
- [ ] The NativeAOT smoke app binds a Signal and CI runs it.
- [ ] The guide on state and Signals in `docs/humans/` shows the API as built.
