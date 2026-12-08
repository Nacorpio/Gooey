# Core framework: from accepted ADRs to a buildable core

Status: ready-for-agent

Grilled with the author on 2026-11-28 in four rounds; every recommendation was accepted. This spec does not repeat what the ADRs decide. It sequences them into milestones, sets the boundaries of the core, and records the decisions the ADRs left open.

## Problem Statement

Gooey has 23 accepted ADRs, twelve feature specs and two architecture spikes, but no production code. Every feature ticket that puts something on screen is blocked on core pieces that exist only as decisions: the quad renderer, the frame loop, Signals, the Command registry, the Animation Clock, layout and virtualization, the automation API and the Overlay layer. Nine feature tickets across six specs name these as "not yet tracked", so nobody can tell what to build first, what each piece must prove before the next starts, or when a given feature becomes unblocked.

## Solution

One umbrella spec for the core, built as ordered milestones. Two tracks without UI (Signals, Commands) run in parallel with the first window. Each milestone is a vertical slice that ends with a Scenario budget passing in CI (ADR-0012) and names the feature tickets it unblocks. Milestones get tickets only when they become next, so tickets never describe code that does not exist yet.

The core covers the framework and its primitives only (Box, Text, Image, a virtualized scrolling list). Built-in Components, the macOS and Linux backends, and comparisons with competitors each get their own spec.

## Milestones

| Milestone | Delivers | Done when (CI gate) | Unblocks |
| --- | --- | --- | --- |
| A. Signals | Signals and Signal Collections, writes from any thread queued to the next frame, Invalidation Causes | allocation tests pass | system-one 06 |
| B. Commands | Command registry, source generator (parameter schema, handler binding, mandatory Command Risk), Key Binding data | generator tests pass | system-one 07 (with the command palette from the `components` spec), terminal-surface 11 |
| M1. First window | A Windows window drawing one rectangle and one line of gamma-correct text through D3D12 in On Demand mode, with a render thread, the platform and GPU interfaces, WARP and recording backends, a minimal Frame Timeline, CI and a NativeAOT smoke app | idle window draws 0 frames; cold start to first frame under 150 ms | none on its own |
| M2. Components | Function Components, the Environment, source-generated Signal bindings, damage tracking, the Animation Clock with timed wake-ups, Hot Reload in debug builds | streaming 100 tokens per second without full relayout | terminal-surface 01 |
| M3. Layout | Public measure-and-arrange protocol, flexbox, positioning, logical directions, scrolling, a virtualized list, Images with texture upload, color emoji and font fallback | layout micro-benchmarks have baselines | animated-images 04 and 07, terminal-surface 08 and 14 |
| M4. Input | Hit testing, Input Events routed through Interceptors and Behaviors, focus, keyboard, Key Bindings invoking Commands, Flight Recorder | Chat List scroll of 100,000 messages at 0 bytes per frame; key-to-photon latency tracked | terminal-surface 05, 09 and 10 |
| M5. Styling | Styles per Part with state selectors, Tokens, scoped Themes, Style Variants, inheritance of text properties | Style resolution micro-benchmarks have baselines | terminal-surface 07 |
| Text editing | IME bridge, caret, selection model, clipboard | editing tests pass, including IME composition | the Text Box in the `components` spec, terminal-surface 10 |
| M6. Animation | Transitions, Springs, Continuous Render Mode switching, render-thread Animations of transform, opacity and clip, reduced motion | 5,000 Elements animated with Springs within budget | none on its own |
| Grid | Grid layout and container queries | layout micro-benchmarks have baselines | none on its own |
| M7. Automation | Automation Tree, Automation Snapshots, act and observe, permission boundary, audit trail, UIA bridge, out-of-process diagnostics channel | automation tests pass through the same paths as user input | animated-images 08, agent-badge 01 |
| M8. Overlays | Overlay layer, with the move to a borderless operating system window when a popup does not fit | popup tests pass in both forms | agent-badge 02 (with components Wave 1) and 07 |

Order rule: dependencies first; between milestones that are equally ready, the one that unblocks more feature tickets goes first. Tracks A and B do not need the renderer, so they start at once.

## User Stories

1. As an app developer, I want to open a window that draws a rectangle and text, so that I can see Gooey render before anything else exists.
2. As an app developer, I want an idle window to draw no frames, so that my chat app uses no GPU time and little battery while nothing changes.
3. As an app developer, I want my app to reach its first frame in under 150 ms when published with NativeAOT, so that it starts faster than its Electron and WPF equivalents.
4. As an app developer, I want text to look at least as crisp as Skia's, so that choosing Gooey for speed does not cost me quality.
5. As an app developer, I want to hold app state in Signals, so that only the Elements that read a changed value update.
6. As an app developer, I want to write a Signal from any thread, so that a background task streaming a model response can just set a value.
7. As an app developer, I want Signal Collections to report each insert, removal and move, so that a long list updates only the items that changed.
8. As an app developer, I want to declare a Command as a record with XML documentation, so that Key Bindings, menus, the palette, tests and Agents all reach it from one declaration.
9. As an app developer, I want the build to fail when a Command has no Command Risk, so that no destructive Command ships with an unstated risk.
10. As an app developer, I want to write UI as C# function Components that take a props record, so that I compose UI the way React does without re-rendering.
11. As an app developer, I want to read the Theme, services and the Command registry from the Environment, so that I do not pass them through every layer.
12. As an app developer, I want bindings between Signals and Element properties generated at compile time, so that they work under NativeAOT without reflection.
13. As an app developer, I want a changed Signal to redraw only the Element that reads it, so that streaming a response at 100 tokens per second costs almost nothing.
14. As an app developer, I want Hot Reload to update a changed Component in a running debug build, so that I iterate on UI without restarting.
15. As an app developer, I want to schedule a wake-up at a given time through the Animation Clock, so that timed work like GIF frames and caret blinking does not keep the window in Continuous mode.
16. As a test author, I want to pause, slow and step the Animation Clock, so that tests of timed behavior are deterministic.
17. As an app developer, I want flexbox layout and positioning, so that I can build app shells and chat layouts I know from CSS.
18. As an app developer, I want layout APIs that use start and end instead of left and right, so that my app can mirror for Arabic and Hebrew without an API change.
19. As an Extension author, I want a public measure-and-arrange protocol, so that I can add my own layouts with the same power as the built-in ones.
20. As an app developer, I want a virtualized list as part of the layout protocol, so that a Chat List of 100,000 messages scrolls at 0 bytes allocated per frame.
21. As an app developer, I want to show Images uploaded once to the GPU, so that pictures and animated images cost one textured quad.
22. As a chat app user, I want emoji and characters missing from the main font to render through fallback fonts, so that every message displays fully.
23. As an app user, I want clicks, taps and keys to reach the right Element, so that the app responds where I act.
24. As an app developer, I want Input Events to pass through Interceptors and Behaviors, so that I can change interaction without subclassing.
25. As a keyboard user, I want focus and keyboard navigation, so that I can use the app without a mouse.
26. As an app user, I want Key Bindings to invoke Commands, so that every shortcut does exactly what the matching menu item or Agent action does.
27. As an app developer, I want the last few seconds of frame data kept in a Flight Recorder, so that I can see what led up to a missed frame.
28. As an app developer, I want to style each Part per state (hover, pressed, focused, disabled, inactive window), so that Components have complete states without per-frame code.
29. As a designer, I want Tokens and scoped Themes, so that I can restyle the whole app or one subtree from data.
30. As a Component author, I want named Style Variants, so that Themes can style my Component's variants without a global cascade.
31. As an app developer, I want font and color to inherit like CSS text properties, so that text styling is predictable.
32. As an app user, I want to type with an input method editor, move the caret and select text, so that text input works in every language.
33. As an app user, I want copy and paste, so that text moves between Gooey apps and others.
34. As an app developer, I want Transitions and Springs that start from the current value and velocity, so that motion never jumps when interrupted.
35. As an app user, I want transform, opacity and clip Animations to stay smooth while the app is busy, so that motion does not stutter.
36. As an app user with reduced motion turned on, I want Animations shortened or skipped, so that the app respects my setting.
37. As an app developer, I want the window to switch to Continuous mode only while an Animation runs, so that the app sleeps again when motion ends.
38. As an app developer, I want grid layout and container queries, so that Components adapt to the size of their container.
39. As an Agent author, I want to query the Automation Tree and take a compact Automation Snapshot, so that an LLM can see the UI within its context.
40. As an Agent author, I want to invoke Commands, set values, focus and scroll through the automation API, so that my Agent operates the app the same way a user does.
41. As an Agent author, I want to wait until a condition holds, so that my Agent knows when its action took effect.
42. As an app developer, I want a permission boundary and an audit trail for automation, so that Agents read and act only where I allow, and users can see what they did.
43. As a screen reader user, I want the app exposed through UI Automation, so that I hear the same UI that Agents see.
44. As a tools author, I want an out-of-process diagnostics channel, so that the Inspector costs the app nothing while it is not connected.
45. As an app developer, I want popups drawn as Overlays, moving to an operating system window when they do not fit, so that menus are fast, themed exactly and never cut off.
46. As a contributor, I want CI to build, test, publish a NativeAOT smoke app and run Scenario budgets on every change, so that regressions are caught when they are made.
47. As a contributor, I want tests to render headlessly, so that CI runners without a GPU can run them.
48. As a contributor, I want exact allocation gates and baseline-relative timing gates, so that noisy runners do not cause false failures while allocations never creep back.
49. As a feature spec author, I want each milestone to name the feature tickets it unblocks, so that I know when my feature can start.

## Implementation Decisions

### Packages and repository layout

- Packages follow ADR-0021: `Gooey` (core, no platform or GPU code), `Gooey.Platform.Windows`, `Gooey.Rendering.D3D12`, `Gooey.Generators`, `Gooey.Testing`. `Gooey.Automation.Mcp` arrives with M7.
- One solution in the `.slnx` format, with each package under `src/`, its tests under `tests/`, BenchmarkDotNet benchmarks and Scenarios under `benchmarks/`, and the NativeAOT smoke app under `samples/`. Package IDs are built from the single name property in `Directory.Build.props`, so a rename stays cheap.

### Platform and GPU

- Windows only in this spec, with the platform interface and the GPU interface of ADR-0016 defined in M1, so that macOS (Metal) and Linux (Vulkan) are new code in their own specs.
- Win32 and Direct3D 12 are reached through `TerraFX.Interop.Windows`, the binding the Chat List spike used: blittable, AOT-clean, and one dependency for both. ADR-0002 left the binding open; this is recorded there as a note.
- Three implementations of the GPU interface: Direct3D 12 on a hardware adapter, Direct3D 12 on the WARP software adapter for CI, and a recording backend that captures the draw list instead of pixels for fast, exact tests.

### Threads and the frame loop

- A render thread exists from M1 (ADR-0024). The UI thread runs input, updates, Signals and layout, then hands an immutable frame packet to the render thread, which records GPU commands and presents. Cross-thread rules of ADR-0007, ADR-0017 and ADR-0008 apply at this boundary.
- The Animation Clock and timed wake-ups arrive in M2, ahead of the rest of the animation system: the frame loop stays in On Demand mode and wakes at the earliest scheduled time. M6 adds Transitions, Springs, Continuous mode switching and render-thread Animations on top of the same clock.

### Text

- HarfBuzz shaping (ADR-0020) and the glyph atlas from M1, with gamma-correct blending and subpixel positioning meeting ADR-0002's condition that text quality stays at Skia's level.
- Color emoji and font fallback chains arrive in M3. Text editing primitives (IME bridge, caret, selection model, clipboard) are a core milestone after M5; the Text Box Component belongs to the `components` spec.

### Layout

- M3 delivers the public measure-and-arrange protocol (ADR-0019) with virtualization inside it, flexbox, positioning, scrolling and logical directions. Grid and container queries follow after M5. The protocol shape is what must be right before 1.0 (ADR-0023); the algorithms behind it can grow.

### Observability

- A minimal Frame Timeline in M1, enough for frame counts, frame times and allocations per frame.
- Invalidation Causes are recorded in track A and M2, when Signal writes and redraws first exist.
- The Flight Recorder arrives in M4. The out-of-process diagnostics channel arrives in M7 and shares the automation permission boundary.
- A research ticket in M1 confirms how EventSource and EventPipe tools work under NativeAOT on .NET 11, which ADR-0011 marks as unverified.

### Spike code

- The Chat List spike is a primary source, not a starting codebase. Decision-rich parts (shaders, atlas packing, HarfBuzz interop, the struct-of-arrays layout) are carried over; everything else is rewritten to the code style in `AGENTS.md`, with documentation and tests.

### Budgets and reference hardware

- Until a dedicated GPU runner exists, the author's development machine is the reference hardware for timing budgets; its specifications are recorded with the first calibrated budget.
- CI runs on WARP. Allocation and frame-count gates are exact; timing gates compare against a baseline from the same runner type, with a tolerance.
- The M1 cold-start budget is not met yet: the reference hardware measures 381 ms (ticket 14), most of it in loading the GPU driver. CI judges the cold start against the WARP baseline of its runner and only warns when the median is over 150 ms, because WARP timings are not the reference hardware's.
- Timing baselines live in `eng/performance-baselines.json`, one per runner type: `reference` for the reference hardware, with its specifications, and one per pinned CI runner image. A timing gate takes the median of 11 runs after one uncounted warm-up run, and fails when the median exceeds the baseline by more than 25 %, or by the runner type's own tolerance where machines of that type differ more (50 % on `github-windows-2025`). CI also measures the base commit on the same machine, alternating the two, and fails when the new commit is more than 10 % slower. A deliberate change of a timing, such as a faster cold start, records a new baseline in the same change.

### Feature blockers

- When the first core tickets are written, the "not yet tracked" blocker lines in feature tickets are rewritten in the same change to name the core milestone or ticket that gates them.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what an app, user or Agent can observe**: drawn output, frames, allocations, the Automation Tree. It never reaches into internal storage, so internals like the Element store can be rewritten without breaking tests.
- **Headless window (`Gooey.Testing`) is the main seam.** A test opens a window on WARP, mounts a Component, writes Signals, sends Input Events, invokes Commands and steps the Animation Clock, then asserts on the Frame Timeline (frames drawn, allocations, Invalidation Causes), the Automation Tree, and golden images. Scenario budgets run through this seam too.
- **Recording backend** is the same seam with a different GPU implementation: tests assert exactly on quads, glyph runs and damage regions without image diffs.
- **Source generator tests** check the generated output and diagnostics of the Command, binding and Signal generators from their inputs.
- **NativeAOT smoke app** is published and run in CI to cover trimming and AOT, which no test runner covers.
- **Micro-benchmarks** (BenchmarkDotNet) cover hot paths in isolation: layout, text shaping, Style resolution, hit testing, Animation advancing (ADR-0012).
- **Test framework: TUnit**, chosen for its source-generated discovery without reflection and parallel execution by default. Test conventions follow `AGENTS.md`.
- **Prior art**: the allocation measurement, paced-frame method and Scenario shape of the Chat List spike and its paced-frame follow-up in `docs/specs/architecture-spikes/`.

## Out of Scope

- Built-in Components beyond the primitives (Button, Text Box, Chat List, the command palette and the rest): a separate `components` spec, which system-one 07 and developer-tools 01 and 03 wait on.
- macOS and Linux, and the Metal and Vulkan backends: one spec each, before the public release.
- Published comparisons with Avalonia, WPF, MAUI and Electron (ADR-0012): their own spec.
- UI Documents (ADR-0013), custom window chrome (ADR-0015, now `docs/specs/window-chrome/spec.md`), the MCP server beyond what M7 needs, and Extensions loading (ADR-0006, now `docs/specs/extensions/spec.md`): later specs.
- `Gooey.Media` (`docs/specs/media/`) and `Gooey.Vector`, split out of the animated-images spec.

## Further Notes

- ADR-0024 records the render thread from M1. ADR-0002 gets a note on the TerraFX binding, and ADR-0016 a consequence on WARP and the recording backend as the headless path.
- Tickets are written for tracks A, B and M1 first, together with the EventSource research ticket; later milestones are ticketed when they become next.
- M4 (Input) is ticketed as core-framework 46 to 57; the feature tickets that waited on it now name the tickets that gate them.
- Guides in `docs/humans/` are updated in the same change as the code that alters the system they describe, as `AGENTS.md` requires.
