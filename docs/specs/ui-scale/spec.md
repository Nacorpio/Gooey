# UI Scale: zoom the whole UI with Ctrl and + and Ctrl and -

Status: ready-for-agent

Grilled with the author on 2026-11-28 in one round; every recommendation was accepted. This spec builds on the core framework spec (Commands and Key Bindings), the desktop-integration spec (per-monitor DPI) and the density spec, which it sits next to.

## Problem Statement

Users expect Ctrl and + and Ctrl and - to make an app larger or smaller, as in every browser and in most chat apps. Gooey has no such setting. Density changes spacing only and leaves text alone, and the operating system's text-size setting affects every app at once. A user with a large monitor, poor eyesight or a crowded screen has no way to scale one Gooey app, and an app developer has to build zoom by hand.

## Solution

**UI Scale** is a multiplier, chosen by the user, on top of the monitor's DPI scale. It makes everything larger or smaller together: text, spacing, icons, images and hit targets. Density and the text-size accessibility setting stay separate, and all three combine. Three Commands step through a list of scales and reset to 100 %; their default Key Bindings are Ctrl and +, Ctrl and - and Ctrl+0, stored as data so apps can rebind them. The scale is app-wide and stored per user, with an API for a per-window scale. A change costs the same as a DPI change: one layout pass and a sharp redraw, with nothing added per frame.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. UI Scale | desktop-integration 04 (per-monitor DPI), core-framework 06 and 08 (Commands, Key Bindings as data) | The multiplier, the steps Token, the three Commands, default Key Bindings, per-user storage, the per-window API, the Automation announcement |
| 2. Toast | Stage 1, components Wave 3 (Toast) | A short Toast showing the new scale |

Tickets are written for Stage 1 only.

## User Stories

1. As an app user, I want Ctrl and + to make the whole app larger and Ctrl and - to make it smaller, so that I can read it comfortably on any monitor.
2. As an app user, I want Ctrl+0 to put the app back to its normal size, so that I can undo zooming in one step.
3. As an app user, I want text, icons, images, spacing and hit targets to grow together, so that the layout keeps its proportions.
4. As an app user, I want the scale to step through familiar values (90 %, 110 %, 125 %…), so that each press makes a clear, predictable change.
5. As an app user, I want my chosen scale to survive a restart, so that I set it once.
6. As an app user, I want the scale to apply to every window of the app, so that new windows open at the size I chose.
7. As an app user with a different DPI on each monitor, I want the scale to stay correct when I move a window between monitors, so that the app looks the same size relative to each monitor.
8. As an app user, I want UI Scale, Density and the system text size to combine, so that I can, for example, use compact Density at 125 %.
9. As a screen reader user, I want the new scale announced, so that I know what changed.
10. As an app developer, I want the shortcuts to be ordinary Key Bindings, so that I can rebind or remove them.
11. As an app developer, I want to opt in to Ctrl + mouse wheel, so that my app can offer it when no Component of mine uses Ctrl + wheel for its own zoom.
12. As an app developer, I want to replace the list of steps, so that my app can offer coarser or finer steps.
13. As an app developer, I want to set a scale for one window, so that, for example, a presentation window can be larger than the rest.
14. As an Agent author, I want the three scale Commands, so that my Agent can zoom the app the way a user does.
15. As an app user on a large screen, I want scaling down to show more information at once, so that dense screens fit even more.
16. As a contributor, I want scale changes tested in a headless window with golden images, so that the result is checked without a real monitor.

## Implementation Decisions

### The multiplier

- The effective scale of a window is the monitor's DPI scale multiplied by the UI Scale. Layout stays in device-independent units; UI Scale changes how many device pixels a unit covers, exactly as DPI does.
- Text size, Density and UI Scale are independent axes. The text-size accessibility setting changes font sizes, Density changes spacing Tokens, and UI Scale multiplies the result.
- A change is handled like a DPI change (desktop-integration 04): Style tables are not rebuilt, layout runs once, glyphs and Paths are re-rasterized at the new scale, and the window redraws once. Frames afterwards allocate 0 bytes.
- The window's outer size does not change when the scale changes; the content reflows inside it.

### Steps

- The steps are a Token: 50, 67, 75, 80, 90, 100, 110, 125, 150, 175, 200, 250 and 300 %. Apps and Themes can replace the list.
- Increase and decrease move to the next step up or down from the current scale, even if the current scale was set to a value between steps through the API. They stop at the ends of the list.

### Commands and Key Bindings

- Three Commands, each with a safe Command Risk (ADR-0010): `view.scale.increase`, `view.scale.decrease` and `view.scale.reset`.
- Default Key Bindings, stored as data (core-framework 08):
  - `view.scale.increase`: Ctrl and +, Ctrl+= (the + key without Shift on US layouts), numpad +.
  - `view.scale.decrease`: Ctrl and -, numpad -.
  - `view.scale.reset`: Ctrl+0, numpad 0.
- Ctrl + mouse wheel is off by default, because Components such as image viewers and canvases use it to zoom their own content. An app turns it on with an option; a Component that handles Ctrl + wheel itself still receives it first.

### Scope and storage

- UI Scale is set for the whole app through the Environment and applies to every window, including windows opened later.
- A per-window API overrides the app-wide scale for one window. The Commands change the scale of the window whose Key Binding fired only if that window has its own scale; otherwise they change the app-wide scale.
- The app-wide scale is stored per user through the same replaceable settings store as Density (density 04), and restored at startup before the first window is shown, so nothing flickers.

### Feedback

- After a change, the Automation Tree raises an announcement with the new value, for example "Zoom 125 %" (ADR-0008).
- A short Toast showing the value comes in Stage 2, after components Wave 3.

### Glossary

- `CONTEXT.md` gains **UI Scale**; the _Avoid_ line of Density points to it.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: the effective scale, the layout, the drawn pixels, allocations, the Automation announcement and the stored setting. It never reaches into layout or rasterizer internals.
- **The headless window in `Gooey.Testing` is the main seam.** Tests invoke the Commands directly and send key chords through the Key Binding resolver.
- **Golden images** (WARP) of a sample screen at 100 %, 150 % and 200 % UI Scale must match the golden images of the same screen at the same effective DPI scale, which proves UI Scale and DPI share one path.
- **DPI and UI Scale combined**: tests change the DPI through the platform service with a UI Scale set, and check the effective scale and a single redraw.
- **Allocations**: frames after a scale change allocate 0 bytes, with the same check as the DPI ticket.
- **A fake settings store**, supplied through its public Strategy, tests storing and restoring the scale. There are no test-only hooks.
- **Scenario** (ADR-0012): the dense Chat List Scenario at 67 % UI Scale, within its frame budget.

## Out of Scope

- Pinch-to-zoom on touchpads and touch screens: it belongs with pen and touch input in Desktop Integration.
- Zooming the content of a single Component, such as an image viewer or a canvas: that is the Component's own behavior.
- Changing the operating system's text-size or display-scale settings.
- Animating the change between scales.

## Further Notes

- Stage 1 is ticketed under `issues/`; the Toast is ticketed when components Wave 3 is next.
- UI Scale needs no new package; it lives in `Gooey` next to DPI handling.
- The settings store is `ISettingsStore` from the settings-and-preferences spec (`docs/specs/settings-and-preferences/spec.md`), with its scopes, policy locks and migration.
