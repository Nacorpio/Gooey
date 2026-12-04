# 16: Mount a function Component

Status: ready-for-agent
Type: task
Blocked by: 15

**What to build:** an app developer writes a Component as a C# function that takes a props record, mounts it in a window, and later unmounts it (ADR-0018). The function runs once and builds Elements; it does not run again when state changes. Components compose: a Component mounts other Components and accepts children.

- [ ] A Component is a static method or a record that takes a props record and returns the Element it built, through public API only.
- [ ] A Component runs exactly once per mount.
- [ ] A Component mounts child Components and accepts children from its caller through its props.
- [ ] A Component registers cleanup during setup; unmounting it removes its Elements and runs the cleanup of the whole subtree exactly once, children before parents.
- [ ] Signal subscriptions made during setup end when the Component is unmounted.
- [ ] A Component that throws during setup leaves no Elements and no subscriptions behind.
- [ ] A headless test mounts a Component, asserts on the recorded draw list, unmounts it and asserts that nothing is left.
- [ ] The NativeAOT smoke app builds its content from a Component.
- [ ] The guide on Elements and Components in `docs/humans/` shows the API as built.
