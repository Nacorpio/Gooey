# 01: Taskbar progress through a platform service

Status: ready-for-agent
Type: task
Blocked by: core-framework 10 (window), and core-framework M2 (the Environment), not yet ticketed

**What to build:** an app shows progress on its taskbar button, for example during a long Agent session or a file transfer, and the progress stays visible while the window is minimized. This ticket also sets the pattern every Desktop Integration feature follows: a platform-neutral service in the core, read from the Environment, implemented for Windows, with a no-op elsewhere.

- [ ] A taskbar service in the core reports `IsSupported` and sets progress as normal, paused, error or indeterminate, with a value from 0 to 1, and clears it.
- [ ] The Windows implementation uses `ITaskbarList3` through `TerraFX.Interop.Windows` and works under NativeAOT.
- [ ] A no-op implementation is used on unsupported platforms and in headless tests, so app code runs everywhere without platform checks.
- [ ] The service is read from the Environment and can be replaced by an app or Extension.
- [ ] Setting progress happens on state changes only and never per frame (ADR-0005); repeated calls with the same value do no work.
- [ ] Tests cover the service through a fake implementation; one manual check of each progress state on Windows is recorded in this file.
