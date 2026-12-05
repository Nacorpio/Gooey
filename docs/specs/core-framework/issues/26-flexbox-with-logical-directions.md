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

- `FlexLayout` is written on the public protocol alone, and a test compiles its source outside the core to keep it so. Its container values are `Axis`, `Wrap`, `ColumnGap`, `RowGap`, `Padding`, `Justification`, `Alignment` and `LineAlignment`. Its layout properties are `Grow`, `Shrink`, `Basis`, `Margin`, `SelfAlignment`, `MinWidth`, `MinHeight`, `MaxWidth` and `MaxHeight`. New types: `LayoutInsets`, `LayoutDistribution` and `FlowDirection`.
- The protocol gained `ILayout.Padding` and `ILayout.MeasureMinimum` (both with defaults), `LayoutChild.Padding` and `LayoutChild.MeasureMinimum`. `StackLayout` implements `MeasureMinimum`. `FlowDirection` is on `Window`, `Element` and `Box`, with the Invalidation Cause `FlowDirectionChanged`. ADR-0028 records both.
- Mirroring happens in one place, `ElementStore.Arrange`, so layouts never read the Flow Direction. The core keeps two smallest sizes for each axis of each Element, and an Element that was asked for one passes a change on to its parent even when both its sizes are given.
- Expected rectangles follow the CSS flexbox specification. Most were checked against headless Chrome 158; some variants were derived by arithmetic, and the tests of the protocol itself and of the stack layout do not come from CSS. Edges are rounded to whole pixels, so thirds of 100 are 33, 34 and 33 where a browser keeps fractions.
- For ticket 27: a Text answers its smallest size in `ElementStore.ComputeMinimum` (`ElementStore.Minimums.cs`), which returned its one line until wrapping was merged. It now returns the longest word along the width, and the height at the given `across` along the height.
- For text alignment: only what a layout places is mirrored. A Text stretched wider than its line still draws from the left edge. Positions given under a parent without a layout are not mirrored.
- Not built: reversed directions and `wrap-reverse`, automatic margins, baseline alignment, percentages and `order`. Minimum and maximum sizes apply only under a flex parent. Margins follow the Flow Direction of the parent, where CSS resolves logical margins by that of the child. `FlowDirection` returns what was set; the effective direction cannot be read.
- Not covered: a wrapping column takes the widest child as its smallest width, and the width of such a column under a parent is not recomputed from its height. A layout that fills the width it is given, such as the masonry in the tests, still fails when a row measures it with no limit and it has no width of its own.
- Not covered: relayout cost grows with the square of the depth when every level of nested flex Elements has a basis (57 layout calls at depth 8, 145 at 16, 1341 at 32). Other nestings grow linearly. `FlexLayoutCostTests` bounds depths 8 and 16. The scratch array of each thread that ran a flex layout is kept at its largest size.
- Not covered: Hot Reload is expected to forget a Flow Direction that a caller set on the root of a Component it mounts again, as it does a position (ticket 24); no test covers it. There are no layout micro-benchmarks, and no frame times were judged.
- Open: tests that compare `GC.GetAllocatedBytesForCurrentThread` before and after failed now and then in full runs on this branch. `Adding_and_removing_over_and_over_allocates_nothing` failed in 3 of 20 runs (7,216 bytes in the two that were captured), and in 70 later runs with extra counters in it, it did not fail but `Reading_after_a_component_is_mounted_allocates_nothing` failed once (6,888 bytes). The base commit c07c767 passed 34 of 34 runs, 10 of them with `DOTNET_GCgen0size` set low. No allocating code was found on the paths of the first test. Both amounts are under one 8 KB allocation context, which points at the counter under garbage collection with the larger suite, but this is not proven.
- Verified: Release build with 0 warnings, 570 tests with 0 failed (apart from the runs above), the style check, the NativeAOT smoke app and the Hot Reload trim check pass, and the token stream Scenario still allocates 101,424 bytes in frames with a new token. A dense WARP window of nested flex Elements allocates 0 bytes on both threads once warm. The flexbox examples of the guides and the `MeasureMinimum` example published in a throwaway NativeAOT app, with the whole `Gooey` assembly rooted, without warnings. The timing part of the token stream script failed on the loaded machine and was not judged. CI has not run on this branch.

