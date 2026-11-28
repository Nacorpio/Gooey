# Creative and pro-tool controls: Pointer Lock, the Scrub Field, Tools, Curves, the Layers Panel, snapping and the Keyframe Timeline

Status: ready-for-agent

Grilled with the author on 2026-11-28 in two rounds; every recommendation was accepted. This is category 24 of the Component categories in the components spec's Further Notes. It builds on the core framework spec (input, Commands, Animation Clock), ADR-0009 (Animations are data), the components spec (Number Box, Tree View, Popover), the advanced-inputs spec (Knob), the unitsnet-extension spec, the viewers-and-canvas spec (Pan and Zoom, Undo Stack, Infinite Canvas, Diagram Surface), the collections-and-boards spec (Reorderable, Move Handler) and the planning-and-scheduling spec (Time Axis).

## Problem Statement

Design tools, video and audio editors, 3D apps, game editors and animation tools share a set of controls that general UI kits lack: number fields you drag to change, a palette of tools with shortcuts that can be held temporarily, curve and easing editors, a layer list with visibility and lock toggles, rulers and guides that things snap to, and a keyframe timeline with a transport bar. Gooey has none of them. Dragging a value stops at the screen edge, each app would invent its own curve type that does not match how Gooey animates, and every canvas and timeline would snap differently.

## Solution

- **In the core**: a public **Pointer Lock** seam (`IPointerLock`) that hides the pointer and wraps it at screen edges, and a public **`Curve`** type that ADR-0009 keyframe Animations accept as their interpolation.
- **In `Gooey.Components`**: the **Scrub Field**, a Tool registry and the **Tool Palette**.
- **In a new `Gooey.Creative` package**: the **Curve Editor**, the **Easing Editor**, the **Layers Panel**, Rulers and Guides, the **Snap Service**, the **Keyframe Timeline** and the **Transport Bar**.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. Precision input and tools | core M4 (input), components Waves 1 to 3, viewers-and-canvas ticket 05 (Undo Stack) | `IPointerLock`, Scrub Field, the Knob on `IPointerLock`, Tool registry, Tool Palette |
| 2. Curves | Stage 1, viewers-and-canvas Stage 1 (Pan and Zoom), planning-and-scheduling ticket 01 (Time Axis) | `Curve` and its Animation support, Curve Editor, Easing Editor |
| 3. Layers, rulers and snapping | Stage 1, collections-and-boards Stage 1 | Layers Panel, Rulers and Guides, Snap Service |
| 4. Timeline | Stages 2 and 3 | Keyframe Timeline, Transport Bar, preview clock, the Animation Timeline adapter |

Tickets are written for Stage 1 only.

## User Stories

### Precision input and tools

1. As a designer, I want to drag a number's label to change it, slower with Shift and faster with Ctrl, so that I adjust values without typing.
2. As a designer, I want a drag to continue past the screen edge, so that I never run out of room.
3. As a designer, I want to click a field to type an exact value with its unit, so that I enter precise numbers.
4. As a designer, I want one undo per drag, so that undo returns to where I started.
5. As an artist, I want tools with single-key shortcuts and flyouts for related tools, so that I switch tools without looking.
6. As an artist, I want to hold a tool's key to use it briefly and return to my previous tool on release, so that I pan or zoom without losing my place.
7. As an app developer, I want to register my own tools, so that my app's tools behave like the built-in ones.

### Curves (Stage 2)

8. As an animator, I want to edit curves with tangent handles and see several curves at once, so that I shape motion precisely.
9. As an animator, I want the curve I edit to play exactly as drawn, so that the editor never lies.
10. As a designer, I want to edit cubic-bezier easings and Springs with a live preview, so that I tune motion by feel.

### Layers, rulers and snapping (Stage 3)

11. As a designer, I want a layer list where I reorder and group by dragging, hide, lock, solo and rename layers, and see thumbnails, so that I manage complex documents.
12. As a designer, I want rulers I drag guides out of, and things that snap to guides, grids and other objects, so that I align precisely.
13. As a user, I want to hold Alt to drag without snapping, so that snapping never fights me.

### Timeline (Stage 4)

14. As an animator, I want a timeline of tracks with keyframes I can select, move, scale, copy and paste, so that I edit animation over time.
15. As an animator, I want play, loop, frame stepping and J, K and L shuttle with timecode, so that I review animation like in video tools.
16. As an app developer, I want to author and preview Gooey's own Animation Timelines in the Keyframe Timeline, so that my app's motion is designed visually.

### Agents, contributors and performance

17. As an Agent author, I want to read layers, curves and keyframes as JSON and edit them through Commands, with each Agent edit undoable in one step, so that my Agent helps with creative work safely.
18. As a contributor, I want pointer lock tested through a fake platform seam, so that wrapping and focus loss are verified without a real cursor.
19. As a user, I want scrubbing, curve editing, large layer lists and large timelines to stay smooth, so that pro tools never stutter.

## Implementation Decisions

### Packages

- The core holds `IPointerLock` on the platform interface and the `Curve` type.
- `Gooey.Components` holds the Scrub Field, the Tool registry and the Tool Palette.
- `Gooey.Creative` holds the Curve Editor, the Easing Editor, the Layers Panel, Rulers and Guides, the Snap Service, the Keyframe Timeline and the Transport Bar.

### Pointer Lock

- `IPointerLock` is a public seam on the platform interface: it hides the pointer, wraps it at screen edges and reports relative deltas.
- It is released on Esc, on focus loss and when the drag ends.
- The Windows implementation uses `ClipCursor` and raw input.

### Scrub Field

- Dragging the label changes the value; Shift is fine and Ctrl is coarse, with step sizes from Tokens.
- Clicking switches to typing; units come from the unitsnet extension (`docs/specs/unitsnet-extension/spec.md`).
- Each drag is one Undo Stack entry.
- Automation exposes the Value pattern with its unit.

### Knob

- The Knob of the advanced-inputs spec uses `IPointerLock` for its vertical drag.

### Tools

- Tools come from an open registry: a name, an icon, a single-key shortcut and an optional flyout group. Shortcut conflicts are reported.
- Exactly one Tool is active, held in a Signal.
- `tool.select` is a Command, so menus, the Command Palette and Agents select Tools.
- **Spring-loaded Tools**: holding a Tool's key activates it, and releasing returns to the previous Tool; if the window loses focus during the hold, the previous Tool is restored.
- The **Tool Palette** is vertical, horizontal or floating; a long press or right click opens a flyout.

### Curves (Stage 2)

- `Curve` is a public core type: keyframes with a time, a value, tangents and an interpolation (constant, linear or Bezier).
- ADR-0009 keyframe Animations accept a `Curve` as their interpolation, so an edited curve plays exactly as drawn.
- **Curve Editor**: overlaid curves in their own colors with a show and hide list; tangent modes auto, aligned, broken, linear and constant; box selection, moving keys, snapping to frames and values; Pan and Zoom with the Time Axis horizontally and a value axis vertically; "frame all" and "frame selection"; one Undo Stack entry per drag.
- **Easing Editor**: a Curve Editor preset that writes cubic-bezier easings and Spring Motion Tokens, with a live preview.

### Layers Panel (Stage 3)

- Built on the Tree View with the Reorderable Behavior; dragging reorders and groups.
- Each row has a visibility eye, a lock, a thumbnail, an inline-renamable name, and optionally a blend mode and an opacity. Alt-clicking the eye solos the layer. Multi-select is supported.
- The data is an app-owned Signal tree; edits go through the Move Handler and the Undo Stack.
- Thumbnails render outside the frame budget and refresh only when their layer changes.

### Rulers, guides and snapping (Stage 3)

- Rulers along a canvas show units and the pointer position; dragging from a ruler creates a guide.
- The **Snap Service** is a public service in `Gooey.Creative`. Sources register with it: guides, a grid, object edges and centers, and keyframes. During a drag it returns the nearest target within a threshold Token and draws a snap line. Holding Alt bypasses snapping.
- The Infinite Canvas, the Diagram Surface, the Curve Editor and the Keyframe Timeline use it.

### Keyframe Timeline and Transport Bar (Stage 4)

- **Keyframe Timeline**: a tree of tracks (layer, then property) on the left and keyframe diamonds on the Time Axis on the right; a playhead that scrubs and snaps to frames at the document's frame rate; timecode as frames, seconds or SMPTE; box selection, moving and scaling keys, copy and paste; a track expands into the Curve Editor.
- It edits an app-owned document through Signals; a built-in adapter maps Gooey's Animation Timelines (ADR-0009) to it, so apps author and preview their own animations.
- **Transport Bar**: play, pause, stop, loop range, step one frame, jump to start and end, J, K and L shuttle, and an editable timecode field.
- It drives a **preview clock** that the Keyframe Timeline and the app read. The preview clock is separate from the Animation Clock, so pausing the preview never pauses the UI.

### Commands and Agents

- Commands: `tool.select`; `layer.*` (show, hide, lock, rename, group, reorder); `curve.*` and `keyframe.*` (add, delete, move, set interpolation); `transport.*`.
- Agents read the layer tree, curves and keyframes as JSON and edit them through these Commands; each edit is a labeled Undo Stack entry.

### Glossary

- `CONTEXT.md` gains a Creative tools section with Pointer Lock, Scrub Field, Tool, Tool Palette, Curve, Curve Editor, Easing Editor, Layers Panel, Snap Service, Keyframe Timeline and Transport Bar.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: values, the active Tool, the undo history, drawn pixels, Automation values and allocations.
- **A fake `IPointerLock`** through the public platform interface scripts relative deltas, edge wraps and focus loss.
- **Scripted Input Events**: Scrub Field drags with modifiers, typing, undo coalescing; Tool shortcuts, spring-loaded holds with focus loss mid-hold, and flyouts.
- **Registry tests**: registering Tools, shortcut conflict reports, and `tool.select`.
- **The headless window in `Gooey.Testing`**, with golden images (WARP) of the Scrub Field and Tool Palette states at each Density, light, dark, high contrast and right-to-left, and Automation assertions on the Scrub Field's Value pattern and unit and the active Tool.
- **Scenarios** (ADR-0012), each at a p99 frame time under 8 ms and 0 bytes allocated per frame after warm-up:
  - Dragging a Scrub Field with pointer wrap at 1,000 Hz pointer input.
  - Stage 2: 50 curves with 10,000 keys while a tangent is dragged.
  - Stage 3: a Layers Panel of 10,000 layers with thumbnails, reordering by drag.
  - Stage 4: a Keyframe Timeline with 2,000 tracks and 100,000 keys, playing and scrubbing.
- **No test-only hooks.**

## Out of Scope

- Brushes, painting engines and layer effects: the app's.
- A node compositor: the Node Graph Editor of `docs/specs/viewers-and-canvas/spec.md` is the building block.
- Audio waveform editing in the Keyframe Timeline.
- Pen pressure and tilt: the core's input spec.

## Further Notes

- Stage 1 is ticketed under `issues/`; later stages are ticketed when they become next.
- `Gooey.Creative` is noted in ADR-0021, and `Curve` in ADR-0009.
