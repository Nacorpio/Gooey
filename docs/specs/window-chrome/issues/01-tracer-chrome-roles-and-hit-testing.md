# 01: Tracer: Chrome Roles and the hit-test map

Status: ready-for-agent
Type: task
Blocked by: core-framework 26 (flexbox), and core-framework 46 (pointer events and hit testing)

**What to build:** a Custom-mode window drags by its Caption while interactive Elements inside it stay clickable, and tests ask which Chrome Role is at any point.

- [ ] Windows have a Chrome Mode property (Native by default); this ticket implements Custom on Windows with a plain Caption.
- [ ] Elements declare Chrome Roles; Client is the default.
- [ ] The hit-test map is built from Chrome Roles when layout changes, never on mouse move, and answering `WM_NCHITTEST` allocates nothing.
- [ ] An Element with a Behavior that handles pointer input counts as Client inside a Caption; `ExcludeFromCaption` forces Client and `DragArea` forces Caption.
- [ ] The headless window answers hit tests through the same code, and tests ask which role is at a point.
- [ ] A Win32 integration test sends real `WM_NCHITTEST` messages to a hidden window and checks the answers.
