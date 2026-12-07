# Color: the color model, the Color Picker, Swatches, the Eyedropper, the Gradient Editor and the Contrast Checker

Status: ready-for-agent

Grilled with the author on 2026-11-28 in two rounds; every recommendation was accepted. This is category 9 of the Component categories in the components spec's Further Notes. It also defines Gooey's color model (ADR-0027), which Tokens, the renderer, gradients (ADR-0019) and paths (`docs/specs/vector/spec.md`) already used without a definition. It builds on the core framework spec, the components spec (Popover, Slider), the collections-and-boards spec (Reorderable), the viewers-and-canvas spec (Undo Stack), the settings-and-preferences spec (`ISettingsStore`) and the review-and-inspection spec (Pixel Loupe, Contrast Overlay).

## Problem Statement

Design tools, drawing apps, theme editors, chart builders, settings screens and presentation tools all let users pick colors, keep palettes, build gradients and check that text stays readable. Gooey has color Tokens, gradients and paths, but no defined color type: nothing says how a color is stored, which color spaces exist, how CSS color strings are read, or in which space gradients blend, so a path and a box with the same gradient could look different. Wide-gamut displays and modern CSS colors (`oklch()`, Display P3) are common, and accessibility rules need a contrast calculation that every tool computes the same way.

## Solution

- **A core color model** (ADR-0027): a public `Color` struct of four `float`s in extended sRGB with straight alpha, conversions to and from linear sRGB, Display P3, HSL, HSV, OKLab and OKLCH, a CSS color parser and formatter, OKLab gradient interpolation by default, and a public `Contrast` utility for WCAG 2.2 and APCA.
- Six Components in `Gooey.Components`:
  - **Color Picker**: an HSV area by default with an OKLCH mode that shows gamut boundaries, hue and alpha sliders, text inputs, a preview, swatches and an eyedropper button.
  - **Color Field**: a swatch button that opens the Color Picker in a Popover.
  - **Swatches**: Swatch Sets from the Theme, the document and recent colors.
  - **Eyedropper**: samples a color in the app, or anywhere on screen when the app allows it.
  - **Gradient Editor**: linear, radial and conic gradients with stops, hints and an interpolation space.
  - **Contrast Checker**: two colors with their WCAG 2.2 ratio and APCA Lc.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. Color model and picker | core M1 (renderer), components Waves 1 to 3, viewers-and-canvas ticket 05 (Undo Stack) | `Color`, conversions, the parser and formatter, `Contrast`, OKLab gradients in the renderer, Color Picker, Color Field, Contrast Checker |
| 2. Swatches and eyedropper | Stage 1, settings-and-preferences Stage 1, collections-and-boards Stage 1, review-and-inspection Stage 1 (Pixel Loupe) | Swatch Sets with the three sources, import and export, the in-app Eyedropper, `IScreenSampler` and its Desktop Duplication default |
| 3. Gradient Editor | Stage 1 | The Gradient Editor, CSS gradient strings |

The Settings Page (settings-and-preferences Stage 2) needs Stage 1 here.

Tickets are written for Stage 1 only.

## User Stories

### The color model

1. As an app developer, I want one color type that every Token, Element, path and Component uses, so that a color means the same thing everywhere.
2. As an app developer, I want to write colors in CSS syntax, including `oklch()` and Display P3, so that I paste colors from design tools and the web.
3. As an app user, I want gradients without muddy middles, so that color transitions look natural.
4. As an app developer, I want a path and a box with the same gradient to look identical, so that mixed drawings stay consistent.
5. As an app developer, I want one contrast calculation shared by the checker, the review overlay and Theme validation, so that every tool agrees on what is readable.

### Picking colors

6. As a user, I want a color area with hue and alpha sliders, so that I pick a color by eye.
7. As a user, I want to type or paste a color as hex, RGB, HSL or OKLCH, so that I enter exact values.
8. As a designer, I want a perceptual OKLCH mode that shows where the screen's gamut ends, so that I pick colors that display as intended.
9. As a user, I want to see the old and new color side by side, so that I compare before I commit.
10. As a keyboard user, I want to move the area thumb with the arrow keys, so that I pick colors without a mouse.
11. As a user, I want dragging in the picker to undo in one step, so that undo returns to the color I started from.
12. As an app developer, I want a compact color field that opens the picker, so that forms and settings stay small.

### Swatches and the eyedropper (Stage 2)

13. As a user, I want my Theme's colors, my document's colors and my recent colors at hand, so that I reuse colors consistently.
14. As a user, I want picking a Theme swatch to keep the link to the Token, so that my color follows the Theme.
15. As a user, I want to reorder, name and group swatches, and import or export them, so that palettes move between tools.
16. As a user, I want to pick a color from anywhere in the app, or anywhere on screen when the app allows it, with a magnifier, so that I match colors precisely.

### Gradients (Stage 3)

17. As a user, I want to build linear, radial and conic gradients by adding, dragging and removing stops, so that I design gradients visually.
18. As a user, I want to choose the space a gradient blends in, so that I control how it looks.

### Contrast

19. As a designer, I want to see whether two colors pass WCAG AA and AAA for normal and large text, with the APCA value too, so that my text stays readable.

### Agents, contributors and performance

20. As an Agent author, I want colors and gradients to cross Automation as CSS strings, so that my Agent reads and sets them easily.
21. As a user, I want an Agent's screen-wide color pick to wait for my confirmation, so that no Agent reads other apps' pixels behind my back.
22. As a contributor, I want conversions tested against published reference values and a fake screen sampler, so that color behavior is verified exactly.
23. As an app developer, I want dragging in the picker to stay smooth at 0 bytes allocated per frame, so that picking colors never stutters.

## Implementation Decisions

### Packages

- The core (`Gooey`) holds `Color`, the conversions, the CSS parser and formatter, and `Contrast`, because Tokens and the renderer need them.
- `Gooey.Components` holds the six Components and the `IScreenSampler` Strategy.

### Color model (ADR-0027)

- `Color` is a public 16-byte struct: four `float`s in **extended sRGB**, gamma-encoded as in CSS, with values outside 0 to 1 for wide gamut and, later, HDR. Alpha is straight, not premultiplied.
- Conversions to and from linear sRGB, Display P3, HSL, HSV, OKLab and OKLCH.
- A CSS color parser for hex, `rgb()`, `hsl()`, `oklch()` and `color(display-p3 …)`, and a formatter that writes the shortest exact CSS string.
- Blending stays in gamma sRGB, as in browsers, for CSS parity (ADR-0019).
- Gradients interpolate in **OKLab** by default; a Token chooses another space. Elements and `Path` use the same interpolation.
- Struct-of-arrays color storage may pack to 8 bits per channel where the values allow.
- The renderer's swap chain stays SDR sRGB; colors outside sRGB display clipped until HDR swap chains exist (`docs/specs/media/spec.md`).

### Contrast

- `Contrast` is a public utility in the core: the WCAG 2.2 contrast ratio with AA and AAA thresholds for normal and large text, and the APCA Lc value, which is informational because APCA is not yet a standard.
- The Contrast Checker, the Contrast Overlay (`docs/specs/review-and-inspection/spec.md`) and Theme validation all use it.

### Color Picker

- An HSV square by default; an OKLCH mode with a lightness and chroma plane that draws the sRGB and Display P3 gamut boundaries.
- Hue and alpha sliders; alpha can be turned off.
- Text inputs for hex, RGB, HSL and OKLCH, each accepting CSS syntax when pasted.
- A preview of the old and new color, recent colors, document swatches and an eyedropper button.
- Arrow keys move the area thumb; Shift moves it ten times further.
- Colors outside sRGB get a warning badge.
- Each change is one Undo Stack entry (`docs/specs/viewers-and-canvas/spec.md`); a drag of the area thumb coalesces into one.

### Color Field

- A swatch button showing the current color; it opens the Color Picker in a Popover. It is the Settings Page's control for color settings (`docs/specs/settings-and-preferences/spec.md`).

### Swatches (Stage 2)

- A **Swatch Set** is a named list of colors, with optional names and groups.
- Three sources: **Theme swatches**, the current Theme's color Tokens, read only, where picking binds the Token and not its value; **document swatches**, owned by the app; and **recent colors**, stored through `ISettingsStore`.
- Swatches reorder with the Reorderable Behavior (`docs/specs/collections-and-boards/spec.md`).
- Import and export of GIMP `.gpl` and CSS custom properties; Adobe `.ase` later.

### Eyedropper (Stage 2)

- Samples inside the app's own windows by default, by reading back Gooey's own render.
- Sampling the whole screen is opt-in through a public `IScreenSampler` Strategy. The Windows default uses DXGI Desktop Duplication.
- While sampling the whole screen, a full-screen click-through Overlay shows a Pixel Loupe; Esc cancels; capture stops as soon as the user picks or cancels.

### Gradient Editor (Stage 3)

- Linear, radial and conic gradients.
- A stop bar: click adds a stop, drag moves it, dragging off or Delete removes it, and the arrow keys move the selected stop. Each stop's color opens the Color Picker. Midpoint hints sit between stops.
- An angle or center handle on a preview, and the interpolation space (OKLab by default).
- The output is the same `Gradient` paint that Elements and `Path` use.

### Automation and Agents

- Colors cross Automation as CSS strings: hex for sRGB where that is exact, otherwise `rgb()` or `color(srgb …)`, and `color(display-p3 …)`, `oklab()` or `oklch()` for colors written in those spaces. Gradients cross as CSS gradient strings.
- The Color Picker exposes the Value pattern and a slider for each channel.
- `color.pick` has the Command Risk "needs confirmation" for Agents when it samples the whole screen, because it reads other apps' pixels.

### Glossary

- `CONTEXT.md` gains a Color section with Color, Color Space, Swatch Set, Color Picker, Color Field, Eyedropper, Gradient Editor and Contrast.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: converted values, parsed and formatted strings, contrast results, drawn pixels, the undo history, Automation values and allocations.
- **Conversion tests** against published reference values (the CSS Color 4 sample conversions and OKLab reference pairs), with round trips through every space.
- **Parser tests** on valid and invalid CSS Color 4 syntax.
- **`Contrast` tests** against WCAG 2.2 examples and published APCA test pairs.
- **Fakes through public Strategies**: `IScreenSampler` and a fake settings store for recent colors.
- **Scripted Input Events** drive the area, the sliders and the inputs; undo coalescing is checked through the Undo Stack's public API.
- **The headless window in `Gooey.Testing`**, with Automation assertions and golden images (WARP) of the picker in HSV and OKLCH modes, gamut boundaries, the Color Field and the Contrast Checker, at each Density, light, dark, high contrast and right-to-left, plus OKLab and sRGB gradients on Elements and on `Path`.
- **Scenarios** (ADR-0012), each at a p99 frame time under 8 ms and 0 bytes allocated per frame after warm-up:
  - Dragging the area thumb in OKLCH mode, redrawing the gamut boundary on every hue change.
  - Stage 2: the screen-wide Eyedropper following the pointer at 4K.
  - Stage 3: dragging a gradient stop while 1,000 Elements filled with that gradient redraw.
- **No test-only hooks.**

## Out of Scope

- HDR and wide-gamut output: waits for HDR swap chains in the renderer.
- Adobe `.ase` import and export in the first version.
- Color management with ICC profiles for images.

## Further Notes

- Stage 1 is ticketed under `issues/`; Stages 2 and 3 are ticketed when they become next.
- ADR-0027 records the color model; vector ticket 05 interpolates gradients as it decides.
