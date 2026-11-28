# Review and inspection: the Components behind the Element Reviewer, the Inspector and in-app feedback

Status: ready-for-agent

Grilled with the author on 2026-11-28 in two rounds; every recommendation was accepted. This is category 27 of the Component categories in the components spec's Further Notes. It defines the Components that the Element Reviewer (`docs/specs/element-reviewer/spec.md`) and the Inspector (`docs/specs/developer-tools/spec.md`) are built from, and the general review Components that any app can use. It builds on the components spec, the collections-and-boards spec (Item Grid), the data-views spec (Tree Grid), the agents spec (Proposed Changes Card, Agent Badge), ADR-0008 (Automation), ADR-0011 (observability), ADR-0012 (Scenarios), ADR-0017 (Invalidation Causes) and ADR-0022 (Overlays).

## Problem Statement

The Element Reviewer and the Inspector are specified as tools, but not the Components they are built from: comparing images, pinning comments on a Part, judging a page, drawing focus order or redraws over a running app, browsing an Element tree. Without a shared set, each tool would build its own, and apps that want the same features at run time (a before/after view, a comparison of two renders, letting users report a problem on the screen they see) would get none of them. Two reviewer features that were dropped as gates (contrast per Part and hit-target size) are cheap to show once overlays exist. The App Shell also has a region called "Inspector", which collides with the tool's name.

## Solution

- **General review Components** in `Gooey.Components`, usable by any app: Image Surface, Image Diff View, Before/After Slider, Synced Compare Viewport, Pixel Loupe, Annotation Pin Layer, Region Marquee, Severity Chip and Performance HUD.
- **Tool Components** in a new `Gooey.Inspection` package, shared by `Gooey.Reviewer` and the Inspector: State Matrix Grid, Review Page Frame, Review Checklist Panel, Carry-Over List, Review Comment Thread, Approval Bar, Issue Filing Sheet, Review Status Badge, Review Inbox, Element Tree View, Element Picker Overlay, Style Cascade View, Automation Tree View, Signal Graph, Accessibility Audit Panel, Announcement Preview, Edit Log, Proposal Card, Token Usage View, Animation Scrubber, Input Recorder and Agent Pre-review Card.
- A **Diagnostics Overlay layer** drawn by the app above every other Overlay, turned on only while a tool is connected or the app asks for it.
- Features 12 and 13 of the developer-tools spec return as informational overlays: the Contrast Overlay and the Hit Target Overlay.
- **Feedback Mode**: app users pin comments on the live screen and send a report through `IFeedbackSink`.
- The App Shell's "Inspector" region is renamed **Details Pane**.

## Stages

| Stage | Starts after | Delivers | Unblocks |
| --- | --- | --- | --- |
| 1. Compare | components Waves 1 to 3, collections-and-boards tickets 06 and 07 (Item Grid) | Image Surface, `IImageComparer`, Image Diff View, Before/After Slider, Synced Compare Viewport, Pixel Loupe, `Gooey.Inspection`, State Matrix Grid | element-reviewer Stages 1, 2 and 5 |
| 2. Annotate and judge | Stage 1, forms-and-flows Stage 2 (Wizard), agents Stage 1 | Annotation Pin Layer, Region Marquee, Severity Chip, Review Comment Thread, Review Page Frame, Review Checklist Panel, Carry-Over List, Approval Bar, Issue Filing Sheet, Review Status Badge, Review Inbox | element-reviewer Stage 2 |
| 3. Diagnostics overlays and Inspector | Stage 1, data-views Tree Grid, core M7 (Automation) | Diagnostics Overlay layer, Element Tree View, Element Picker Overlay, Style Cascade View, Automation Tree View, Signal Graph, Performance HUD, Redraw Flash, Focus Order, Hit Target and Contrast overlays, Accessibility Audit Panel, Announcement Preview | developer-tools 02, element-reviewer Stage 4 |
| 4. Edit and feel | Stage 3, developer-tools 01 (Property Grid) | Edit Log, Proposal Card, Token Usage View, Animation Scrubber, Input Recorder | element-reviewer Stages 3 and 4 |
| 5. Agents | Stage 2, agents Stage 1 | Agent Pre-review Card | element-reviewer Stage 6 |
| 6. Feedback Mode | Stages 2 and 3 | Feedback Mode, `IFeedbackSink` | apps |

Tickets are written for Stage 1 only.

## User Stories

### Comparing

1. As a reviewer, I want the golden image, the new render and a heatmap of changed pixels side by side, so that I see exactly what changed.
2. As a reviewer, I want anti-aliasing noise shown apart from real changes, so that I do not chase differences nobody can see.
3. As a reviewer, I want changed regions boxed, so that I find a small change in a large image.
4. As a reviewer, I want to wipe between two renders with a slider, so that I judge a change in place.
5. As a reviewer, I want two to four renders to pan and zoom together, so that I compare the same detail in each.
6. As a reviewer, I want to zoom until single pixels are sharp squares and read each pixel's color, so that I check pixel snapping and blur.
7. As a contributor, I want the golden-image tests and the reviewer to compare images the same way, so that CI and the reviewer agree.
8. As an app developer, I want before/after and diff views in my own app, so that my users compare documents, photos or designs.

### The state matrix

9. As a reviewer, I want every state, Style Variant and Theme Variant of a Component in one scrollable grid, so that I see every combination at once.
10. As a reviewer, I want to filter the grid and open any cell full size, so that I focus on what I am judging.

### Annotating and judging (Stage 2)

11. As a reviewer, I want to pin a numbered comment on a Part of a render or of a live Element, so that my comment points at exactly what I mean.
12. As a reviewer, I want a pin to follow its Element when the layout changes, and to be marked detached when the Element is gone, so that comments stay meaningful.
13. As a reviewer, I want each Review Page to ask for a rating, a comment and what would make it better, so that every review is complete.
14. As a reviewer, I want to see which pages I answered or skipped and which earlier issues are still open, so that nothing is forgotten.
15. As a reviewer, I want to preview an issue before it is filed and to approve or request changes in one place, so that my judgement is recorded correctly.
16. As a maintainer, I want to see each Component's review state and the Components waiting for review, so that I know what needs attention.

### Diagnostics overlays and the Inspector (Stage 3)

17. As a developer, I want to see the Element tree of a running app, pick an Element on screen and see why its Style won, so that I understand what is drawn.
18. As a developer, I want a heads-up display of frame time, allocations and the Signals that caused redraws, so that I find performance problems while I use the app.
19. As a developer, I want redrawn regions flashed in the color of the Signal that caused them, so that I see wasted work.
20. As a reviewer, I want focus order, hit areas and contrast ratios drawn over the app, and a transcript of what a screen reader announces, so that I judge accessibility with facts.
21. As an app developer, I want these overlays to cost nothing unless a tool is connected or I turn them on, so that shipping apps pay nothing.

### Editing and feel (Stage 4)

22. As a reviewer, I want a log of my Property Grid edits and to turn the ones I keep into a Proposal, so that an Agent can apply them.
23. As a reviewer, I want to see which Tokens a Part uses and their value in each Theme Variant, so that I fix the Token, not the Part.
24. As a reviewer, I want to pause, step and slow down Animations, and to record and replay my input, so that I judge motion and interaction precisely.

### Agents (Stage 5)

25. As a reviewer, I want an Agent's pre-review findings with evidence, and to accept or dismiss each one, so that the Agent saves me time without deciding for me.

### Feedback Mode (Stage 6)

26. As an app user, I want to pin comments on the screen I see and send them with a screenshot, so that I report a problem precisely.
27. As an app developer, I want feedback reports with the Element path, an Automation Snapshot, the environment and the recent frames, sent to my own backend, so that I can reproduce the problem.
28. As an app user, I want my passwords and other sensitive fields left out of any report, so that feedback never leaks secrets.

### Performance

29. As an app developer, I want comparing two 4K images to take under 50 ms off the UI thread, and panning to stay smooth at 400% zoom, so that the review tools are as fast as the framework.

## Implementation Decisions

### Packages

- `Gooey.Components` holds the general Components: Image Surface, Image Diff View, Before/After Slider, Synced Compare Viewport, Pixel Loupe, Annotation Pin Layer, Region Marquee, Severity Chip, Performance HUD, and the `IImageComparer` and `IFeedbackSink` Strategies.
- `Gooey.Inspection` is new and holds the tool Components. `Gooey.Reviewer` and the Inspector depend on it; ADR-0021 gets a note.
- The element-reviewer and developer-tools specs use these Components instead of defining their own.

### Image Surface

- A minimal image view: pan by drag and wheel, zoom from 10% to 6,400%, nearest-neighbour sampling above 100% so single pixels stay sharp, and a pixel grid from 800% up.
- Zoom in, zoom out, fit and 100% are Commands with keyboard bindings.
- The Image Surface is Pan and Zoom (`docs/specs/viewers-and-canvas/spec.md`) with the Image primitive; the Image Viewer is a preset on it.

### Image comparison

- `IImageComparer` is a public Strategy. The default compares pixels perceptually: a YIQ color delta against a threshold Token, with anti-aliasing detection, as in pixelmatch.
- Anti-aliased pixels get their own color in the heatmap and do not count as changes.
- Changed pixels are grouped into boxed regions by connected components.
- The comparison runs SIMD on a worker thread; results are cached by the hashes of the two images.
- The golden-image test runner in `Gooey.Testing` uses the same comparer, so CI and the reviewer agree.

### Comparison views

- **Image Diff View**: the golden image, the new render and the heatmap, with the region boxes; built on the Synced Compare Viewport.
- **Before/After Slider**: a horizontal or vertical wipe between two Image Surfaces, moved by drag or the arrow keys.
- **Synced Compare Viewport**: two to four Image Surfaces that pan and zoom together.
- **Pixel Loupe**: a magnifier showing each pixel's color, its sub-pixel offset and blur warnings (feature 14).

### State Matrix Grid

- Built on the Item Grid (`docs/specs/collections-and-boards/spec.md`): one axis per dimension (interaction state, Style Variant, Theme Variant) from the review metadata, filters per axis, and a cell that opens full size in a Synced Compare Viewport.

### Annotation (Stage 2)

- **Annotation Pin Layer**: an Overlay of numbered pins on a render or a live Element.
- Each pin stores its image coordinates and an **Element Anchor**: the Element path, the Part and an offset relative to the Part's bounds. On a screenshot the coordinates are used; on a live Element the anchor is used and the pin follows layout. A pin whose anchor no longer resolves falls back to its coordinates and is marked detached.
- The same anchor is used by the Review Record's pinned comments and by Feedback Mode.
- **Region Marquee** draws a rectangle that snaps to Part bounds and saves the crop. **Severity Chip** shows blocker, major, minor or polish with a color Token per level.

### Judging and approval (Stage 2)

- **Review Page Frame**: a Wizard Step with the subject, a 1 to 5 rating, a comment, and a required "what would make it better?" answer below 5.
- **Review Checklist Panel**: every Review Page as answered, skipped with a reason, or open.
- **Carry-Over List**: the previous review's issues and Proposals, each marked resolved, open or regressed.
- **Review Comment Thread**: a Comment Thread anchored to a pin, with a severity and a resolved state.
- **Approval Bar**: Approve, Request changes and Quick approve Commands, refusing approval while a blocker or major issue is open.
- **Issue Filing Sheet**: a preview of the issue (crop, edit log, labels) before `IReviewIssueSink` files it.
- **Review Status Badge**: unreviewed, stale, quick or approved, from the version hash. **Review Inbox**: Components waiting for review, by staleness or pull request.

### Diagnostics Overlay layer (Stage 3)

- Drawn by the app above every other Overlay (ADR-0022). It is on only while the Inspector or the Element Reviewer is connected, or when the app turns it on, so it costs nothing otherwise (ADR-0011).
- It reads only public diagnostics data: Invalidation Causes (ADR-0017), the Automation Tree, layout bounds and frame statistics. The connected tool sends overlay requests over the diagnostics channel.
- Overlays: Element Picker (hover highlight with margin, padding and Part bounds), Redraw Flash (regions colored by the Signal that caused them), Focus Order (numbers and arrows in tab order), Hit Target (hit areas, flagging those under a minimum size Token) and Contrast (the contrast ratio of each Part's text and icons).
- The Hit Target and Contrast overlays only inform: no pass or fail gate and no CI check (features 12 and 13 of the developer-tools spec, which were not taken as gates).

### Performance HUD (Stage 3)

- Shows a frame-time graph with p50 and p99 against the 8 ms budget, bytes allocated per frame, the top five Invalidation Causes, draw calls and GPU time.
- Sits in a corner of the Diagnostics Overlay layer and lets clicks through. Apps may turn it on themselves, for example in debug builds.
- It allocates 0 bytes per frame; its own cost is reported on its own line and left out of the measured numbers.

### Inspector building blocks (Stage 3)

- **Element Tree View**: a virtualized Tree Grid (`docs/specs/data-views/spec.md`) whose nodes stream lazily over the diagnostics channel as they are expanded. Search runs in the app process and returns paths. Selection stays in sync with the Element Picker and the Property Grid. Badges mark invisible, offscreen and Automation-only Elements.
- **Style Cascade View**: the resolved Style of each Part, showing which Style, Style Variant or Token won.
- **Automation Tree View**: the Automation Snapshot beside the Element tree.
- **Signal Graph**: the Signals an Element depends on and the Elements a Signal updates.
- **Accessibility Audit Panel**: pass, fail or note results for focus order, the focus ring, reachable Commands and names, with the Focus Order, Hit Target and Contrast overlays.
- **Announcement Preview**: a transcript of what the Automation Tree announces in each state.

### Editing and feel (Stage 4)

- **Edit Log**: Property Grid edits as old and new values, kept or reverted, with selection to build a Proposal.
- **Proposal Card**: a Proposal with a C# and UI Document preview and Apply and Discard Commands, following the agents spec's Proposed Changes Card.
- **Token Usage View**: the Tokens a Component or Part uses, which Theme sets each, and the value in each Theme Variant.
- **Animation Scrubber**: pause, step and slow down the Animation Clock, with Spring curves.
- **Input Recorder**: records and replays Input Events and lists the states reached and the states expected but not reached.

### Agent Pre-review Card (Stage 5)

- Follows the Proposed Changes Card pattern (`docs/specs/agents/spec.md`) and shows the Agent Badge.
- Each finding has evidence: a crop, the Part, the rule and the reason. Accepting a finding turns it into a pin with a severity; dismissing it records the reason, which feeds the next pre-review.

### Feedback Mode (Stage 6)

- A Command turns on Feedback Mode: the user pins comments on the live screen with the Annotation Pin Layer and the Region Marquee.
- The report holds a screenshot, the Element Anchor of each pin, an Automation Snapshot, the environment (as in the Review Record) and the Flight Recorder's recent frames.
- Reports go through the public `IFeedbackSink` Strategy. Gooey ships only saving to a file and copying to the clipboard; apps supply their own backend.
- Text from fields marked sensitive (password boxes and secrets) is never included, in the screenshot or the snapshot.

### Details Pane

- The App Shell's "Inspector" region is renamed **Details Pane** in the app-shell-and-navigation spec and in `CONTEXT.md`. The name Inspector belongs to the developer tool.

### Glossary

- `CONTEXT.md` gains a Review and inspection section with Image Surface, Image Comparer, Diagnostics Overlay layer, Annotation Pin, Element Anchor, Feedback Mode, State Matrix Grid and Performance HUD, and renames the App Shell's Inspector region to Details Pane.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app, tool or Agent can observe**: diff counts, region boxes, the anti-aliasing classification, drawn pixels, pin positions, Automation values and allocations. It never reaches into the SIMD internals.
- **Fixture image pairs**: identical, anti-aliasing noise only, a one-pixel shift, a color change, and several changed regions.
- **A fake `IImageComparer`** through the public Strategy for view tests; later stages add a fake diagnostics channel and a fake `IFeedbackSink`.
- **Scripted Input Events** drive panning, zooming, the slider, the loupe and pins.
- **The headless window in `Gooey.Testing`**, with Automation assertions and golden images (WARP) of the diff colors, the slider, the pixel grid and the matrix, at each Density, light, dark, high contrast and right-to-left.
- **Scenarios** (ADR-0012):
  - An Image Diff View of two 4K images: the comparison under 50 ms off the UI thread, and panning at 400% zoom at a p99 frame time under 8 ms and 0 bytes allocated per frame.
  - A State Matrix Grid of 5,000 cells: scrolling at the same budgets.
  - Stage 3: an Element Tree View of 1,000,000 Elements, expanding and searching; the Performance HUD adds under 0.2 ms per frame and 0 bytes.
- **No test-only hooks.**

## Out of Scope

- A hosted backend for feedback reports: apps supply `IFeedbackSink`.
- Pass or fail gates for contrast and hit targets.
- Screenshots of other design systems (feature 20).

## Further Notes

- Stage 1 is ticketed under `issues/`; later stages are ticketed when they become next.
- Later ideas, not in any stage: Onion Skin Overlay, Contact Sheet, Rating Aggregate, Review History Timeline, Agent Annotation Ghosts, Review Prompt Chips, Latency Meter, Budget Bar, Token Override Tray, Dimension Strip, Context Stage and Stress Content Picker.
- The Contrast Overlay computes its ratios with the core `Contrast` utility of `docs/specs/color/spec.md`.
- The Severity Chip registers its levels (blocker, major, minor, polish) as Status Kinds and draws with the Status Indicator (`docs/specs/monitoring-and-live-status/spec.md`, Stage 3).
- The Review Comment Thread is a preset of the Comment Thread of `docs/specs/collaboration/spec.md`, and Element Anchors are one of its Comment Anchor kinds.
