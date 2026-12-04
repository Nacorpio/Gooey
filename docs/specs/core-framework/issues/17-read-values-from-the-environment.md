# 17: Read values from the Environment

Status: resolved
Type: task
Blocked by: 16

**What to build:** a Component reads values it needs, such as an app service or the Command registry, from the Environment instead of receiving them through every layer, and a subtree can provide its own value (ADR-0018). Themes themselves arrive in M5; this ticket delivers the mechanism they will use.

- [x] A Component reads a value from the Environment by its type, through public API and without reflection.
- [x] An app provides values when it creates a window, and a Component provides values to its subtree; the nearest provider wins, and sibling subtrees are not affected.
- [x] The window provides its own services, including the Command registry.
- [x] Reading a value that nothing provides fails with an error that names the type; a Component can also ask without failing.
- [x] A value that changes over time is provided as a Signal, so only the Elements that read it update.
- [x] Reading allocates nothing after the Component is mounted.
- [x] A headless test replaces a service for one subtree and observes the difference in what is drawn.
- [x] The guide on Elements and Components in `docs/humans/` explains the Environment.

## Comments

- Public API: the `EnvironmentValues` class (`Empty`, `With<T>`, `Get<T>`, `TryGet<T>`), `ComponentSetup.Environment` and `ComponentSetup.Provide<T>`, `WindowOptions.Environment`, `Window.Environment`, and an optional `environment` argument on the `HeadlessWindow` constructor and `HeadlessWindow.OpenOnWarp`.
- The type is not named `Environment`, which would clash with `System.Environment` in files that use Gooey.
- A value is keyed by exactly the type it was provided as. Values with different meanings need different types, such as a record around each `Signal<Color>`.
- A Component provides its values before it adds its Element. They apply to that Element and everything mounted inside it, while the Component runs or later, because each Element keeps the Environment it was created in.
- The window provides a `CommandRegistry`, its `FrameQueue` and itself; a value the app provides for one of these types replaces the window's. Each window has its own registry unless the app shares one.
- The Environment is read through a Component's setup or the window. There is no read through an Element handle yet; add one when Behaviors or Interceptors need it.
