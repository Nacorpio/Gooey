# 16: Mount a function Component

Status: resolved
Type: task
Blocked by: 15

**What to build:** an app developer writes a Component as a C# function that takes a props record, mounts it in a window, and later unmounts it (ADR-0018). The function runs once and builds Elements; it does not run again when state changes. Components compose: a Component mounts other Components and accepts children.

- [x] A Component is a static method or a record that takes a props record and returns the Element it built, through public API only.
- [x] A Component runs exactly once per mount.
- [x] A Component mounts child Components and accepts children from its caller through its props.
- [x] A Component registers cleanup during setup; unmounting it removes its Elements and runs the cleanup of the whole subtree exactly once, children before parents.
- [x] Signal subscriptions made during setup end when the Component is unmounted.
- [x] A Component that throws during setup leaves no Elements and no subscriptions behind.
- [x] A headless test mounts a Component, asserts on the recorded draw list, unmounts it and asserts that nothing is left.
- [x] The NativeAOT smoke app builds its content from a Component.
- [x] The guide on Elements and Components in `docs/humans/` shows the API as built.

## Comments

- Public API: the `Component<TProps>` delegate, `ComponentSetup` (`AddBox`, `AddText`, `Mount`, `OnCleanup`), and `Mount` on `Window`, `Element`, `Box` and `Text`.
- There is no separate unmount call or Component tree: a Component's lifetime is that of the Element it returned. It must add exactly one Element through its setup and return it.
- Subscription ownership is ambient: any Signal or Signal Collection subscription made on the UI thread while a Component runs belongs to it. A lazily created service that subscribes for itself during a setup would lose its subscription at unmount; add an opt-out if that case appears.
- A subscription disposed during a notification is now skipped by that notification.
