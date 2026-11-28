# Vector: paths, SVG and Lottie

Status: ready-for-agent

Grilled with the author on 2026-11-28 in two rounds; every recommendation was accepted. This spec takes over decisions 3, 5 and 6 of the animated-images spec (`docs/specs/animated-images/spec.md`), which put SVG and Lottie in one `Gooey.Vector` package, and adds back the path rendering that ADR-0002 deferred ("paths ... added back only when needed").

## Problem Statement

Gooey's renderer draws quads, SDF shapes and glyphs, but not arbitrary paths. That blocks more than SVG: CSS clip paths (ADR-0019), charts, custom shapes in Components and vector icons all need paths. Chat apps, Gooey's main target, also receive SVG images and Lottie animations (stickers, reactions, loading animations) that must stay sharp at any DPI. Bitmaps blur when scaled, and Skia, the usual way to get paths, is what ADR-0002 chose not to depend on. An SVG or Lottie file from a chat is also untrusted input that can try to exhaust memory or reach the network.

## Solution

The core renderer gains a public `Path` type and draws fills, strokes, gradients and clip paths. The rendering approach is chosen by measurement in a probe, against numeric targets for speed and for quality no worse than Skia's, and recorded in ADR-0025. On top of it, the `Gooey.Vector` package parses SVG and Lottie with its own NativeAOT-safe parsers and shows both through one Vector Image Component. Untrusted files are bounded by strict limits and can never run code or fetch anything. Animated sources follow the same playback rules as animated images: they wake the window only when a frame is due, pause off screen and respect reduced motion. Colors follow the Theme through `currentColor` and Token mapping.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 0. Probe | core M1 | The path rendering approach, chosen by measurement and recorded in ADR-0025 |
| 1. Paths in core | Stage 0, core M3 | The public `Path` API, fills, strokes, gradient paints, clip paths, caching across frames and DPI changes |
| 2. Static SVG | Stage 1, components Wave 1 | The SVG parser, security limits, Vector Image, `currentColor`, the resvg conformance corpus |
| 3. Lottie | Stage 2, core M2 (Animation Clock) | Lottie 1.0 core features, dotLottie, playback rules, Token mapping |
| 4. More SVG | Stage 2, core M6 (Animation) | SVG `text`, filters, patterns, SMIL and CSS animation |
| 5. SVG icon sets | Stage 2 | SVG icon sets as a Token, alongside the icon font |

Tickets are written for the next stages only. Stage 0 and Stage 1 are ticketed first, because Stage 1 cannot be designed before the probe chooses an approach.

## User Stories

### Paths

1. As an app developer, I want a public `Path` type with fills and strokes, so that I can draw charts and custom shapes without a second graphics library.
2. As a Component author, I want to build paths every frame without allocating, so that animated shapes stay at 0 bytes per frame.
3. As an app developer, I want non-zero and even-odd fills, strokes with caps, joins, miter limits and dashes, and linear and radial gradients, so that I can draw what designers hand me.
4. As an app developer, I want to clip any Element by a path, so that CSS-style clip paths work (ADR-0019).
5. As an app user, I want paths to look as smooth as in a browser, so that Gooey apps never look jagged.
6. As an app user, I want paths to stay sharp when I move the window to a monitor with a different DPI, so that nothing blurs.
7. As an app developer, I want a screen with thousands of vector icons to cost little more than the same icons drawn as glyphs, so that dense screens stay fast.

### SVG

8. As an app developer, I want to show an SVG file in a Vector Image, so that logos, illustrations and icons stay sharp at any size.
9. As an app developer, I want paths, basic shapes, `viewBox`, transforms, groups, `use` and `defs`, fills, strokes, gradients, `clipPath`, `mask` and opacity supported, so that typical SVG from design tools renders correctly.
10. As an app developer, I want SVG `currentColor` to follow the surrounding text color, so that monochrome icons follow the Theme.
11. As a chat app developer, I want an SVG from an untrusted sender unable to run scripts, fetch resources or expand entities, so that an image cannot attack the app.
12. As a chat app developer, I want SVG beyond size and complexity limits refused with an error I can show, so that a hostile file cannot hang the app.
13. As an app developer, I want SVG text, filters, patterns and SVG animations later, so that richer files work too.
14. As an app developer, I want to register an SVG icon set as a Token, so that I can use my own icons with the Icon Component.

### Lottie

15. As a chat app developer, I want to play Lottie animations and dotLottie files in a Vector Image, so that stickers and reactions animate smoothly.
16. As an app developer, I want shape layers, precomps, transforms, eased keyframes, trim paths, masks, mattes, gradients, repeaters and image layers supported, so that typical After Effects exports play correctly.
17. As an app developer, I want Lottie expressions never executed, so that an animation file cannot run code.
18. As an app developer, I want Lottie colors mapped to Tokens by layer or slot name, so that an animation follows light, dark and high contrast.

### Playback and loading

19. As an app developer, I want an animated Vector Image to wake the window only when its next frame is due, so that idle screens stay idle.
20. As an app developer, I want animations to pause off screen, so that a long chat full of stickers costs nothing for what nobody sees.
21. As an app user with reduced motion turned on, I want animations to show a still frame until I play them, so that the app respects my setting.
22. As an app developer, I want the same file shown many times to be parsed once, so that a popular sticker costs one model.
23. As an app developer, I want files parsed off the UI thread with a placeholder sized from the file, so that the UI never stalls and the layout does not jump.
24. As an Agent author, I want play, pause, seek, loop and speed as Commands, so that my Agent controls animations the way a user does.

### Contributors and tests

25. As a contributor, I want the recording backend to show exactly which paths, clips and paints are drawn, so that renderer tests need no image diffs.
26. As a contributor, I want the resvg test suite and Skottie reference frames as references, so that conformance is measured, not guessed.
27. As a contributor, I want the parsers fuzzed in CI, so that hostile files are found before users send them.

## Implementation Decisions

### Packages

- The `Path` API and path rendering live in the core (`Gooey`) and the renderer (`Gooey.Rendering.D3D12`), behind the GPU interface of ADR-0016.
- `Gooey.Vector` holds the SVG and Lottie parsers, their models and the Vector Image Component. It depends on `Gooey` and `Gooey.Components`. ADR-0021 gets a note.

### The path rendering probe (Stage 0)

- A spike compares three approaches: (a) rasterizing path coverage on the CPU into an atlas at the exact device scale, cached like glyphs; (b) analytic coverage on the GPU over tiled path segments; (c) tessellation with MSAA. A combination, such as (a) for static paths and (b) for animated ones, is allowed.
- Targets, on the reference machine:
  - **Static**: 2,000 icons of 24 px on screen at 0 bytes per frame, with GPU time no more than 1.5 times that of the same icons drawn as glyphs.
  - **Animated**: a Lottie-like scene with 200 changing paths at 60 fps, within 1 ms of GPU time and 0.5 ms of CPU time per frame.
  - **Quality**: on the resvg path and stroke subset, per-pixel error against the reference renders no worse than Skia's; a DPI change shows a sharp result on the next frame.
- An approach that misses any target is dropped, even if it wins on others.
- The result is ADR-0025, "Path rendering", with the measurements, as in ADR-0002's Measurement section. The spike code stays in `docs/specs/architecture-spikes/`.

### The `Path` API (Stage 1)

- `Path` is an immutable geometry type: move, line, quadratic and cubic Bézier, arc and close.
- A reusable builder creates paths without allocating after warm-up.
- Paints are solid colors and linear and radial gradients with spread modes, shared with ADR-0019 gradients.
- Fills use non-zero or even-odd rules. Strokes have width, caps, joins, miter limit and dashes.
- Any Element can be clipped by a path, and clips nest.
- The API is public; built-in code, including `Gooey.Vector`, uses only it (ADR-0004).
- Paths are cached across frames and redrawn sharply on a DPI change; damage tracking covers them like other draws.

### SVG

- The parser reads SVG over `XmlReader` with DTD processing prohibited, and builds a model that renders through the `Path` API. It is NativeAOT-safe. Existing .NET SVG libraries depend on Skia or System.Drawing and are not used.
- **Stage 2 scope**: paths, basic shapes, `viewBox` and `preserveAspectRatio`, transforms, groups, `use` and `defs`, fill and stroke with dashes, caps and joins, linear and radial gradients, `clipPath`, `mask` and opacity.
- **Stage 4**: `text` (through HarfBuzz, ADR-0020), filters (through ADR-0019's blur and drop shadow), patterns, and SMIL and CSS animation.
- **Never**: scripts, `foreignObject`, and external references of any kind.
- **Limits**: file size, element count, nesting depth and path segment count, with defaults and per-host overrides. Anything beyond a limit is refused with an error.
- `currentColor` resolves to the foreground Token of the surrounding text.

### Lottie

- The parser reads Lottie JSON over `System.Text.Json` with source generation, and dotLottie (`.lottie`) archives.
- **Stage 3 scope**: the Lottie Animation Community spec 1.0: shape layers, precomps, transforms, keyframes with Bézier easing, trim paths, masks, mattes, gradients, repeaters and image layers. Text layers come later.
- **Expressions are never executed**: a layer that uses them renders its keyframed values and reports a warning.
- Lottie colors map to Tokens by layer or slot name, including dotLottie themes.
- The same kind of limits as SVG apply: file size, layer count, nesting and path segment count.

### The Vector Image Component

- One Vector Image Component takes an SVG or Lottie source. Its size comes from `viewBox` or the Lottie canvas unless layout gives it one.
- Animated sources play on the Animation Clock with timed wake-ups at the file's own frame rate, so the frame loop stays in On Demand mode (ADR-0007). They pause off screen. With reduced motion they show a still frame (the first, or one the app chooses) until played.
- Play, pause, seek, loop and speed are Commands (ADR-0010). The Automation Tree reports role, name and playback state (ADR-0008).
- The Icon Component's Slot accepts a Vector Image. In Stage 5, an SVG icon set can be registered as a Token, alongside the Lucide icon font, which stays the default.

### Loading and caching

- Bytes come through a source Strategy of the same kind as images use.
- Parsing runs off the UI thread; a placeholder sized from the file shows until it finishes.
- Parsed models and path caches are shared per source (Flyweight), as for animated images.

### Glossary

- `CONTEXT.md` gains **Vector Image** and **Path**.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what an app, user or Agent can observe**: the draws the renderer receives, the pixels, frames and wake-ups, allocations, the Automation Tree and errors. It never reaches into parser or renderer internals.
- **The recording backend** asserts exactly which paths, clips and paints are drawn, without image diffs (core spec).
- **Golden images on WARP** check rendered quality with a small tolerance, as in the components spec.
- **The resvg test suite** (MIT) supplies a committed SVG conformance subset with reference PNGs; the pass rate is tracked and only grows.
- **Skottie reference frames** for a set of Lottie files are rendered once and committed; Gooey's frames are compared at chosen times.
- **Stepping the Animation Clock** tests Lottie timing, pausing off screen and reduced motion deterministically.
- **A fake byte source** simulates slow, truncated and hostile files.
- **Fuzzing**: the SVG and Lottie parsers are fuzzed in CI.
- **Scenarios** (ADR-0012): 2,000 vector icons on screen, and a Lottie with 200 paths, both at 0 bytes per frame and within budget.
- There are no test-only hooks; fakes are passed only through public Strategies.
- **Prior art**: the Chat List and paced-frame spikes (ADR-0002) for the probe's method; the animated-images spec for playback, visibility and memory rules.

## Out of Scope

- PDF output and other vector export.
- Executing Lottie expressions or SVG scripts, ever.
- Editing SVG or Lottie (a vector editor).
- Rive and other animation formats.
- Rasterizing SVG or Lottie into bitmaps as the display path.

## Further Notes

- Stages 0 and 1 are ticketed first; later stages are ticketed when they become next.
- The markdown spec's SVG in Markdown and the components spec's vector icons wait for Stage 2.
- The animated-images spec keeps its decisions 3, 5 and 6 as history; this spec is where they are built.
