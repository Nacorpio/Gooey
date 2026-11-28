# 02: Extended mode on Windows

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** an app draws into the Title Bar area while Windows keeps its own caption buttons, shadow and rounded corners.

- [ ] `WM_NCCALCSIZE` removes the top caption and keeps the invisible resize borders on the left, right and bottom.
- [ ] `DwmExtendFrameIntoClientArea` extends the frame, so DWM draws the caption buttons, the shadow and the rounded corners.
- [ ] Gooey reports the area the DWM caption buttons cover, so the Title Bar leaves room for them.
- [ ] Snap Layouts, Aero Snap and double-click to maximize work, checked on the reference machine.
- [ ] A Win32 integration test checks the client area and the hit-test answers in Extended mode.
