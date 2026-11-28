# Window Chrome: custom Title Bars that keep native window behaviors

Status: ready-for-agent

Grilled with the author on 2026-11-28 in two rounds; every recommendation was accepted, with one change: the alignment of the Title Bar's content is customizable. This spec turns ADR-0015 into tickets and does not repeat what it decides: Chrome Modes, Chrome Roles, the Title Bar as a normal Component, interactive Elements staying interactive, and window actions as Commands. It builds on the core framework spec (layout, input, Commands, Automation), the components spec (Wave 1) and the desktop-integration spec (per-monitor DPI, Mica, dark title bars). It takes over the public fullscreen API that the media spec needs.

## Problem Statement

Chat apps, editors and tools put tabs, search and account menus in the Title Bar, as Discord, Slack, VS Code and Teams do. An app developer using Gooey can only use the operating system's Title Bar today. Building a custom one by hand on Windows means answering `WM_NCHITTEST`, adjusting `WM_NCCALCSIZE`, keeping the DWM shadow and rounded corners, making Snap Layouts appear over a self-drawn maximize button, translating non-client mouse messages so the buttons show hover and pressed states, fixing the maximized inset, and keeping the content in step while the window is resized. Most frameworks get one of these wrong: windows that cannot snap, buttons that do not highlight, or stretched content during a resize.

## Solution

Every window has a Chrome Mode: Native (the default), Extended, Custom or Borderless, and any window can enter Fullscreen. In Extended and Custom mode, Elements declare Chrome Roles; the platform layer builds a hit-test map from them whenever layout changes and answers the operating system's hit-test questions from it, so dragging, double-click to maximize, Aero Snap, the system menu and Snap Layouts all keep working. The Title Bar is a normal Component in `Gooey.Components`, with Slots, Styles and Tokens, so a Theme restyles it and an app can replace it. Live resizing draws each new size before presenting, and a Scenario proves it shows no stale frames.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. Extended and Custom on Windows | core M3 (layout), M4 (input), M7 (Automation), components Wave 1, desktop-integration 04 (per-monitor DPI) | Chrome Roles and the hit-test map, Extended mode, Custom caption buttons with Snap Layouts, resizing and the maximized inset, live resize, the Title Bar Component, window Commands, the system menu and Automation |
| 2. Borderless and Fullscreen | Stage 1 | The Borderless Chrome Mode and the Fullscreen window state, including the public fullscreen API the media spec uses |
| 3. macOS and Linux | each platform's backend | ADR-0015's macOS and Linux consequences, implemented in those backends |

Tickets are written for Stage 1 only.

## User Stories

### Using custom chrome

1. As an app developer, I want windows to use the operating system's Title Bar by default, so that a plain app looks native with no work.
2. As an app developer, I want to switch a window to Extended mode with one property, so that I can draw tabs and search into the Title Bar while Windows keeps its own caption buttons.
3. As an app developer, I want Custom mode with Gooey-drawn caption buttons, so that the whole window matches my Theme.
4. As an app developer, I want to put tabs, search or menus in the Title Bar's Leading, Center and Trailing Slots, so that I use the space the way modern apps do.
5. As an app developer, I want to choose how the title and the Center Slot are aligned (start, centered in the window, centered in the remaining space, or end), so that the Title Bar matches my design.
6. As an app developer, I want interactive Elements in the Title Bar to stay clickable while the empty space around them still drags the window, so that I do not mark drag regions by hand.
7. As an app developer, I want to force an Element to be draggable or not, so that I can handle the cases the automatic rule gets wrong.
8. As an app developer, I want to replace the Title Bar Component with my own, so that I can build any design as long as I assign Chrome Roles.

### Native behaviors

9. As a Windows 11 user, I want hovering the maximize button to show Snap Layouts in every Chrome Mode, so that a custom window snaps like any other.
10. As a user, I want to drag the window by its Title Bar, double-click it to maximize, and drag it to a screen edge to snap, so that it behaves like a native window.
11. As a user, I want Alt+Space and a right-click on the Title Bar to open the system menu, so that the window works the way I expect.
12. As a user, I want the caption buttons to show hover and pressed states, so that they feel as responsive as native ones.
13. As a user, I want to resize the window from every edge and corner, including the top, so that custom chrome costs me nothing.
14. As a user, I want a maximized window's Title Bar to stay fully visible, so that nothing is clipped at the top of the screen.
15. As a user, I want the window's shadow and rounded corners kept, so that it looks at home on Windows 11.
16. As a user, I want the content to follow the window while I resize it, with no stretched or stale picture, so that resizing feels smooth.
17. As a user, I want the Title Bar to look different when the window is inactive, so that I can tell which window has focus.
18. As a user with "show accent color on title bars" turned on, I want custom Title Bars to follow it when the Theme allows, so that my setting is respected.
19. As a user with several monitors at different scales, I want the Title Bar to keep its size and crispness on each monitor and at every UI Scale, so that it looks right everywhere.

### Keyboard, Agents and accessibility

20. As a keyboard user, I want Alt+F4 to close the window, and Win+Up and Win+Down to keep working, so that platform shortcuts are unchanged.
21. As a screen reader user, I want the Title Bar and its buttons announced with their native roles and names, so that a custom window sounds the same as a native one.
22. As an Agent author, I want minimize, maximize, restore, close and fullscreen as Commands, so that my Agent manages windows the way a user does.
23. As an app user, I want closing a window with unsaved work to ask first, also when an Agent closes it, so that nothing is lost.

### Later modes

24. As a gadget, splash screen or game developer, I want a Borderless mode with no Title Bar and no borders, so that my window is only my content.
25. As a game, presentation or media app developer, I want a public fullscreen API for any window, so that I can show content edge to edge and leave with Esc.

### Contributors

26. As a contributor, I want to test hit testing in a headless window by asking which Chrome Role is at a point, so that the rules are tested without a real window.
27. As a contributor, I want a Win32 integration test that sends real hit-test and non-client mouse messages, so that the platform layer is covered in CI.
28. As a contributor, I want a Scenario that counts stale frames during a scripted resize, so that smooth resizing is a CI gate.

## Implementation Decisions

### Chrome Modes and window state

- Chrome Modes: **Native** (the default), **Extended**, **Custom** and **Borderless**. Borderless has no Title Bar and no borders; Resize Border roles remain available in it. Borderless comes in Stage 2.
- **Fullscreen** is a window state, not a Chrome Mode; any window can enter it through a public API, and Esc leaves by default. It comes in Stage 2 and replaces the fullscreen API the media spec planned to add.
- Gooey's app templates and samples use Extended mode.

### Extended mode on Windows

- `WM_NCCALCSIZE` removes the top caption and keeps the invisible resize borders on the left, right and bottom. `DwmExtendFrameIntoClientArea` extends the frame, so DWM still draws the caption buttons, the shadow and the rounded corners.
- Gooey draws the rest of the Title Bar, leaving room for the DWM caption buttons.

### Custom mode on Windows

- Gooey draws the caption buttons. The hit-test map answers `HTMINBUTTON`, `HTMAXBUTTON` and `HTCLOSE` over them, so Windows 11 shows Snap Layouts over the maximize button.
- Because Windows then sends the mouse to those buttons as non-client messages (`WM_NCMOUSEMOVE`, `WM_NCLBUTTONDOWN`, `WM_NCLBUTTONUP`, `WM_NCMOUSELEAVE`), the platform layer translates them into normal Input Events for the Elements with caption-button Chrome Roles, so hover, pressed and focus states work like any Button.

### Hit testing

- The hit-test map is built from Chrome Roles whenever layout changes, never on mouse move, and answering `WM_NCHITTEST` allocates nothing.
- Any Element with a Behavior that handles pointer input counts as Client inside a Caption (ADR-0015). `ExcludeFromCaption` forces Client; `DragArea` makes a non-interactive child a Caption.
- The same hit-test code serves the Win32 window and the headless window.

### Resizing, the maximized inset and DPI

- The native invisible borders handle resizing on the left, right and bottom. At the top, a resize band inside the Title Bar, 6 device-independent pixels by default (a Token), answers `HTTOP`, `HTTOPLEFT` and `HTTOPRIGHT`. Custom apps can add Resize Border roles.
- A maximized window gets a top inset equal to the resize border, so the Title Bar is not clipped.
- On a DPI change (desktop-integration 04) or a UI Scale change (`docs/specs/ui-scale/spec.md`), the Title Bar height, the caption buttons and the hit-test map are recomputed.

### Live resize

- Windows use `WS_EX_NOREDIRECTIONBITMAP` with a flip-model swap chain. While the user drags a border, the operating system runs a modal size loop on the UI thread; the render thread draws each new size and presents in step with it, so no stale or stretched content shows.
- A Scenario drives a scripted resize and counts stale frames, with a budget of 0.

### The Title Bar Component

- In `Gooey.Components`, with Parts (Root, Icon, Title, caption buttons) and Slots (Leading, Center, Trailing). By default the icon and title sit in Leading and the caption buttons at the end.
- **Alignment is customizable** through Style properties that a Theme or app can set as Tokens: the title's alignment (Start, Center in the window, Center in the remaining space, End; default Start) and the Center Slot's alignment (the same values; default Center in the window).
- Height is a Token, 32 device-independent pixels by default, and follows Density.
- It has an `inactive` state, follows the system's accent-color-on-title-bars setting when the Theme allows, and stays transparent where Mica is on (Mica itself belongs to the desktop-integration spec).
- An app can replace the Component entirely, as long as it assigns Chrome Roles.

### Commands, keyboard and Automation

- Commands (ADR-0010): `window.minimize`, `window.maximize`, `window.restore`, `window.close` and `window.fullscreen` (Stage 2). `window.close` has a Command Risk that asks first when the app reports unsaved state.
- Alt+Space and a right-click on a Caption open the native system menu in every Chrome Mode. Alt+F4 runs `window.close`; Win+Up and Win+Down stay with the operating system.
- The Title Bar has role `titlebar`; the caption buttons carry the native roles and names Narrator reads on a native window (ADR-0008).

### Platforms and packages

- Stages 1 and 2 are Windows only. ADR-0015's macOS rules (full-size content view, moved native buttons in Extended mode) and Linux rules (client-side decorations, `xdg_toplevel` move and resize requests) are requirements for those backends.
- No new package: Chrome Modes and Chrome Roles live in `Gooey`, the Title Bar in `Gooey.Components`, and hit testing and live resize in `Gooey.Platform.Windows`.

### Glossary

- The Chrome Mode entry in `CONTEXT.md` gains Borderless. Fullscreen stays a plain word for a window state.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: the Chrome Role at a point, the hit-test answer, Element states, drawn pixels, frames presented during a resize, the Automation Tree and Commands. It never reaches into the hit-test map's storage.
- **The headless window in `Gooey.Testing`** answers hit tests through the same Chrome Role code as Win32, so tests ask which role is at a point.
- **A Win32 integration test** in CI creates a hidden window and sends real `WM_NCHITTEST` and non-client mouse messages, checking the answers and the translated Input Events.
- **Golden images** (WARP) of the Title Bar in each Chrome Mode, active and inactive, maximized, right-to-left, with each alignment and with Slot content.
- **A live-resize Scenario** (ADR-0012) counts stale frames during a scripted resize, with a budget of 0, and checks 0 bytes allocated per frame afterwards.
- **Automation Tree assertions** for the Title Bar and caption buttons, and Command tests including the unsaved-state Risk.
- **Manual checklist on the reference machine**, recorded in the ticket that closes Stage 1: Snap Layouts over the maximize button in Extended and Custom mode, the DWM shadow and rounded corners, Aero Snap, double-click to maximize, the system menu, and moving between the 144 Hz and 60 Hz monitors.
- **No test-only hooks.**

## Out of Scope

- Mica, Acrylic and dark title bars in Native mode: the desktop-integration spec.
- Tabs that tear off into new windows: a later spec.
- Window placement memory (size and position restored at startup): a later spec.
- Multiple Title Bar rows or a ribbon.
- macOS and Linux implementations until their backends exist.

## Further Notes

- Stage 1 is ticketed under `issues/`; Stages 2 and 3 are ticketed when they become next.
- The media spec's fullscreen API now comes from Stage 2 of this spec; media's Video Player waits for it.
