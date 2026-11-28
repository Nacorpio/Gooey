# 10: A window that clears to a color, On Demand, on a render thread

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** an app opens a Windows window that shows a solid color, presents a frame only when something changes, and renders on its own thread. This is the first slice through the platform, the GPU and the frame loop, and the place where the interfaces that macOS and Linux later implement are defined (ADR-0016).

- [x] A platform interface in the core, implemented for Windows with Win32 through `TerraFX.Interop.Windows`, opens, resizes and closes a window.
- [x] A GPU interface in the core, implemented with Direct3D 12 through `TerraFX.Interop.Windows`, clears and presents a swap chain, using the waitable swap chain for pacing (ADR-0007).
- [x] The UI thread hands an immutable frame packet to a render thread, which records and presents it (ADR-0024); the UI thread never touches GPU objects.
- [x] A minimal Frame Timeline counts presented frames and records frame time and allocations per frame on both threads.
- [x] An idle window presents 0 frames, and a resize presents exactly the frames it needs.
- [x] The core package contains no platform or GPU code (ADR-0021).

## Comments

- Core seams (namespace `Gooey`): `Window` (On Demand; `Background`, `Invalidate`, `Resize`, `Flush`, `Close`, `Timeline`), `Color`, `PixelSize`, `WindowOptions`. `Gooey.Platform`: `IPlatform` (`CreateWindow`, `Run`, `DispatchPending`, `Wait`), `IPlatformWindow`, `IPlatformWindowEvents`, `NativeSurface`. `Gooey.Rendering`: `IGpuBackend` (`CreateSurface`, called on the render thread), `IGpuSurface` (`WaitUntilReady`, `Render(in FramePacket)`), `FramePacket`. `Gooey.Diagnostics`: `FrameTimeline`, `FrameRecord`.
- Windows: `Win32Platform` (per-monitor DPI aware v2, sizes in physical pixels) and `Direct3D12Backend` (flip-discard, 2 buffers, BGRA8 UNORM, `SetMaximumFrameLatency(1)` and the waitable object, `Present(1, 0)`). The backend takes the first hardware adapter and falls back to WARP when there is none; ticket 11 should add an option that forces WARP.
- Tests drive `Window` through `tests/Gooey.Tests/FakePlatform.cs` and `FakeGpuBackend.cs` (test doubles of the public interfaces, frames run only when the test calls `RunPendingFrames`, then `window.Flush()`). They are a starting point for the recording backend of ticket 11. Steady frames allocate 0 bytes on both threads with the fake backend.
- `Flush` and closing wait through `IPlatform.Wait` (`MsgWaitForMultipleObjectsEx` with `QS_SENDMESSAGE` on Windows), because releasing or resizing a swap chain can send messages to the UI thread; a plain `Join` deadlocked on close. Never block the UI thread on the render thread any other way.
- The smoke app now opens a window, checks 1 frame, 1 for a resize and 0 while idle for 250 ms, then closes; `--interactive` keeps it open. Verified by eye with `PrintWindow`: the client area is the cleared color after a 20-step resize, and closing exits cleanly.
- On the development machine `CreateSwapChainForHwnd` often takes 5 to 8 seconds, equally on the UI thread, likely an injected overlay (Discord runs). Ticket 14 (cold start) needs to measure this on a clean machine. Until the first present, the window shows its default background.
