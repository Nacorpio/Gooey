# 10: A window that clears to a color, On Demand, on a render thread

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** an app opens a Windows window that shows a solid color, presents a frame only when something changes, and renders on its own thread. This is the first slice through the platform, the GPU and the frame loop, and the place where the interfaces that macOS and Linux later implement are defined (ADR-0016).

- [ ] A platform interface in the core, implemented for Windows with Win32 through `TerraFX.Interop.Windows`, opens, resizes and closes a window.
- [ ] A GPU interface in the core, implemented with Direct3D 12 through `TerraFX.Interop.Windows`, clears and presents a swap chain, using the waitable swap chain for pacing (ADR-0007).
- [ ] The UI thread hands an immutable frame packet to a render thread, which records and presents it (ADR-0024); the UI thread never touches GPU objects.
- [ ] A minimal Frame Timeline counts presented frames and records frame time and allocations per frame on both threads.
- [ ] An idle window presents 0 frames, and a resize presents exactly the frames it needs.
- [ ] The core package contains no platform or GPU code (ADR-0021).
