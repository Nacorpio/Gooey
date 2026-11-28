# 03: Custom caption buttons and Snap Layouts

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** in Custom mode, Gooey draws the caption buttons, they show hover and pressed states like any Button, and Windows 11 still shows Snap Layouts over the maximize button.

- [ ] The hit-test map answers `HTMINBUTTON`, `HTMAXBUTTON` and `HTCLOSE` over Elements with the Minimize, Maximize and Close Button Chrome Roles.
- [ ] `WM_NCMOUSEMOVE`, `WM_NCLBUTTONDOWN`, `WM_NCLBUTTONUP` and `WM_NCMOUSELEAVE` over those buttons are translated into normal Input Events, so hover, pressed and focus states work.
- [ ] Clicking a button runs its window Command; pressing and releasing outside it does not.
- [ ] Snap Layouts appear over the maximize button on Windows 11, checked on the reference machine.
- [ ] A Win32 integration test sends the non-client messages and checks the translated Input Events and states.
