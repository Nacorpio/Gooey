---
status: accepted
---

# Custom Window Chrome keeps the operating system's window behaviors

Each window has a Chrome Mode: Native (the operating system draws the Title Bar), Extended (the app draws into the Title Bar area while the operating system keeps its caption buttons), or Custom (the app draws all of the Window Chrome). In Extended and Custom mode, Elements declare a Chrome Role (Caption, Minimize Button, Maximize Button, Close Button, Resize Border, or Client, which is the default), and the platform layer answers the operating system's hit-test questions from those roles. The operating system then keeps doing what users expect from a native window: dragging, double-click to maximize, edge snapping, the system menu, and Snap Layouts on Windows 11. Reimplementing these behaviors in Gooey was rejected: they differ per platform and version, and some, such as Snap Layouts, can only be shown by the operating system itself.

## Rules

- **The Title Bar is a normal Component** with Parts (Root, Icon, Title, caption buttons) and Slots (Leading, Center, Trailing), styled by Styles and Tokens, so a Theme restyles it too (ADR-0014). An app can replace it entirely with its own Component, as long as it assigns Chrome Roles.
- **Interactive Elements stay interactive.** An Element that handles input, such as a tab or a search box, inside a Caption region acts as Client, so clicks reach it while the empty space around it still drags the window.
- **Window actions are Commands**: `window.minimize`, `window.maximize`, `window.close`, so Key Bindings, caption buttons and Agents share them (ADR-0010), and caption buttons appear in the Automation Tree with their roles (ADR-0008).
- **Platform conventions by default.** Caption buttons sit on the right on Windows and on the left on macOS. On macOS, Extended mode moves the native window buttons instead of replacing them.

## Consequences

- **Windows**: the platform layer answers `WM_NCHITTEST` from Chrome Roles and keeps the DWM shadow and rounded corners. A maximized window extends past the screen edges, so the Title Bar needs a matching inset.
- **macOS**: Extended and Custom modes use a full-size content view.
- **Linux on Wayland**: compositors such as GNOME require client-side decorations anyway; drags and resizes are sent as `xdg_toplevel` move and resize requests, so the compositor still snaps.
- **Live resize**: the renderer must present in step with the window while it is being resized, or the new area shows stale or stretched content.
- **Inactive windows**: the Title Bar can be styled differently when its window does not have focus.
- **Games**: borderless and fullscreen windows are further Chrome Modes in the same model.
