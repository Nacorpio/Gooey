# 04: Resizing, the maximized inset and DPI

Status: ready-for-agent
Type: task
Blocked by: 02, and desktop-integration 04 (per-monitor DPI)

**What to build:** a window with custom chrome resizes from every edge and corner, stays unclipped when maximized, and keeps its Title Bar right on every monitor and at every UI Scale.

- [ ] The native invisible borders resize the left, right and bottom edges.
- [ ] A top resize band inside the Title Bar, 6 device-independent pixels by default (a Token), answers `HTTOP`, `HTTOPLEFT` and `HTTOPRIGHT`.
- [ ] Custom apps can add their own Resize Border roles.
- [ ] A maximized window gets a top inset equal to the resize border, so the Title Bar is not clipped.
- [ ] A DPI change or a UI Scale change recomputes the Title Bar height, the caption buttons and the hit-test map.
- [ ] Tests cover each edge and corner, the maximized inset, and DPI and UI Scale changes in a headless window.
