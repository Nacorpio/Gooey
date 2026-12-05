# 25: Lay out children through the measure-and-arrange protocol

Status: resolved
Type: task
Blocked by: 24

**What to build:** an app gives an Element a layout, and its children are measured and placed by it. The protocol is public (ADR-0019), and the first built-in layout, a stack along one axis, is written on that protocol alone, so an Extension can write a layout with the same power.

- [x] A public protocol measures children within constraints and arranges them in a rectangle, using logical directions (start and end).
- [x] A stack layout places children one after another along one axis, and uses only public APIs (ADR-0004).
- [x] A test project writes a layout of its own on the same protocol.
- [x] The window's size reaches the root, so a resize lays out again.
- [x] A change lays out only what it affects: an unchanged subtree under unchanged constraints is not measured again, and the Invalidation Cause says why layout ran.
- [x] Elements whose parent has no layout keep the positions they were given.
- [x] Layout that settles on the same result presents no new Damage, and a steady frame with layout allocates 0 bytes.
- [x] An ADR records the shape of the protocol and how virtualization fits inside it, because the shape must be right before 1.0 (ADR-0023).
- [x] The guides in `docs/humans/` show the protocol as built, including the custom layout example in the extending guide.

## Comments

- The protocol is `ILayout` (`Measure`, `Arrange`) over `LayoutChildren` and `LayoutChild`, with `LayoutConstraints`, `LayoutSize` and `LayoutRect`. `StackLayout` (`Axis`, `Gap`, `Alignment`) is written on it alone, and a test compiles its source outside the core to keep it so. Children carry values for their parent's layout through `LayoutProperty<T>`. ADR-0028 records the shape.
- New members: `Window.Layout`; `Element.Layout`, `LayoutBounds`, `InvalidateLayout`, `GetLayoutValue` and `SetLayoutValue`; `Box.Layout` and `LayoutBounds`; `Image.LayoutBounds`. New Invalidation Causes: `LayoutChanged`, `LayoutChildrenChanged` and `LayoutSizeChanged`.
- Changed meaning: `Bounds`, `Position` and `Origin` return what the app gave. `WindowPosition`, `Text.Bounds` and `LayoutBounds` say where the Element is, and reading them runs pending layout, on the UI thread only when something is pending. A width or height of `0` means no own size on that axis.
- A pass starts at the highest ancestor whose size can depend on a change. Each Element keeps two measurements, and is arranged again only when invalidated or given another size. The queue and child stack are sized with the Element store.
- A layout may not change the window while it runs. `Arrange` cannot rely on `Measure` having run.
- For ticket 26: the one place that maps start to a physical side is `ElementStore.Arrange`. For ticket 27: a Text answers `Measure` in `ElementStore.Compute`, which today only clamps the size of its one line. For ticket 30: read the virtualization section of ADR-0028; mounting a child during a pass needs the "no changes during layout" rule lifted for that subtree, and its Texts shaped before it is measured.
- Not covered: virtualization is only described, so nothing proves the shape holds it until ticket 30. There is no right-to-left flow direction yet, so start is the left edge. There is no padding, margin or minimum and maximum size (ticket 26). A Text given less room than its line draws past it, as nothing wraps or clips yet.
- Not covered: a Group without a layout of its own takes no room in its parent's layout, so the Group `MountEach` returns needs one before its rows stack. `Box`, `Text` and `Image` reach `InvalidateLayout` and the layout values only through an `Element` handle.
- Not covered: Hot Reload forgets layout values that a caller set on the root of a Component it mounts again, as it does a position (ticket 24). No test covers Hot Reload with layout.
- Not covered: when a layout throws, the frame that ran it fails after it is handed over, and layout is not retried until something invalidates it again.
- Not covered: there are no layout micro-benchmarks; the repository has no benchmark project yet. No Scenario uses a layout, and no frame times were judged.
- Verified: Release build with 0 warnings, 469 tests with 0 failed, the style check, the NativeAOT smoke app and the Hot Reload trim check pass, and the token stream Scenario still allocates 101,424 bytes in frames with a new token and 0 in other ticks. A dense WARP window of 300 laid-out rows allocates 0 bytes on both threads in steady and relayout frames. A throwaway NativeAOT app that used `StackLayout`, the test project's layout and a layout value published and placed its Elements as expected. CI has not run on this branch.

