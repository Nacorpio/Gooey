# 26: Flexbox with logical directions

Status: resolved
Type: task
Blocked by: 25

**What to build:** an app builds app shells and chat layouts with flexbox as known from CSS, written with start and end so the same code mirrors for Arabic and Hebrew.

- [x] Row and column directions, grow, shrink, basis, wrapping onto new lines, gap, padding, margin, alignment and justification, and minimum and maximum sizes.
- [x] Every API uses logical directions; no public member says left or right.
- [x] A flow direction on a subtree mirrors the layout for right-to-left.
- [x] Expected rectangles in tests come from what CSS does with the same input, including cases where shrinking meets a minimum size.
- [x] Flexbox uses only the public protocol.
- [x] Layout of a dense window of nested flex Elements allocates 0 bytes once warm.
- [x] The guides in `docs/humans/` show flexbox as built.

## Comments

- `FlexLayout` is a record on the public protocol alone (ADR-0004): `Direction` (`Row`, `Column`), `Wrap` (`NoWrap`, `Wrap`, `WrapReverse`), `Gap` (shorthand for `ItemGap` and `LineGap`), `Padding`, `AlignItems`, `JustifyContent` and `AlignContent`. A child sets `Grow`, `Shrink`, `Basis`, `Margin`, `AlignSelf`, `MinWidth`, `MinHeight`, `MaxWidth` and `MaxHeight` as layout properties. New types: `FlexDirection`, `FlexWrap`, `FlexDistribution`, `FlowDirection` (`Inherit`, `Ltr`, `Rtl`) and `LayoutThickness` (`Start`, `Top`, `End`, `Bottom`).
- Flow direction: `Window.FlowDirection` and `Element.FlowDirection` (also on `Box`). It is resolved per parent in `ElementStore.Arrange`, the one place that maps start to a side, from the width the parent was arranged in. Changing it arranges every layout below again and measures nothing again.
- Protocol addition: `LayoutChild.MeasureContent(constraints, axis)` gives what a child holds apart from the size the app gave it along an axis. Flexbox needs it for the automatic smallest size of an item. Its latest answer is kept per Element and forgotten with the other measurements. No existing layout changed.
- Expected rectangles come from Chromium: `tests/Gooey.Tests/FlexLayoutTests.cs` has 46 cases, each laid out in Chromium with the CSS properties its summary names, including shrinking that meets `min-width`, the automatic minimum, wrapping with every `align-content`, `wrap-reverse`, padding and margins, nested app-shell and chat layouts, and right-to-left rows, columns and wrapped columns. Sizes match to 0.02 px, as a browser snaps to 1/64 px.
- The scratch space of a pass is on the stack for up to 24 items and rented from `ArrayPool` above that, so a warm pass allocates nothing. A dense window of 240 nested flex rows, with a flow direction change among the frames, allocates 0 bytes on the UI thread (portable test); the WARP variant for both threads mirrors the stack layout one and runs on Windows only.
- Not covered: auto margins, baseline alignment, `order`, percentages and `box-sizing`; sizes are border-box. The automatic smallest size of an item that holds a layout that can shrink is what that layout wants with no limit, not its CSS minimum content, so give such an item a `MinWidth` or `MinHeight`. Fractions of a pixel are kept as CSS keeps them, so a centered item can sit on a half pixel (the stack layout floors it).
- Not covered: nothing wraps a Text yet (ticket 27), so a Text in a flex item is as wide as its line and its automatic minimum is that line. No Scenario uses flexbox and no frame times were judged, and there are no flex micro-benchmarks (ticket 35).
- Not covered here: the existing tests that need Windows fonts, the picture decoder or Direct3D 12 cannot run on the Linux machine this was built on. The 9 tests of the layout-related classes that run there give the same result with and without this change, and the flex tests run on a headless platform with fake fonts. The Windows-only checks (the WARP allocation test, the existing layout tests, the style script and the NativeAOT smoke app) have not run.
