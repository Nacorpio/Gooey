# 11: Headless windows in CI

Status: ready-for-agent
Type: task
Blocked by: 10

**What to build:** tests open Gooey windows on CI runners that have no GPU, and assert on frames and pixels. This is the main test seam of the core: every later milestone tests through it.

- [x] `Gooey.Testing` opens a window that renders through Direct3D 12 on the WARP software adapter, with no visible window required.
- [x] A recording backend implements the GPU interface by capturing the frame packet's draw list, so tests can assert on it exactly without pixels.
- [x] Tests can read the Frame Timeline: frames presented, frame times and allocations per frame.
- [x] A golden-image helper compares a rendered frame with a stored reference, with a clear diff on failure.
- [x] CI asserts the idle-window budget (0 frames presented while nothing changes) and a golden image of the cleared window.

## Comments

- API (`Gooey.Testing`): `HeadlessWindow` (`new HeadlessWindow(gpu, size)`, `HeadlessWindow.OpenOnWarp(size)`, `Window`, `Platform`, `Gpu`, `Timeline`, `RenderFrames()`, `Capture()`), `HeadlessPlatform` (no OS window; surfaces are `NativeSurfaceKind.None`; frames run only in `RunPendingFrames` or `DispatchPending`), `RecordingGpuBackend` (`Frames`, `LastFrame`), `GoldenImage` (`AssertMatches`, `Save`, `Load`) and `GoldenImageMismatchException`. Core additions in `Gooey.Rendering`: `FrameImage`, `Rgba32` and `IFrameCapture` (a backend that can read back its last offscreen frame).
- `Direct3D12Backend { UseWarp = true }` forces WARP. For a `NativeSurfaceKind.None` surface it renders into an offscreen BGRA8 texture, copies each frame into a readback buffer and waits for the GPU before `Render` returns; `CaptureLastFrame()` converts to RGBA. Steady frames on WARP allocate 0 bytes on both threads (asserted in `WarpRenderingTests`).
- The recording backend records whole `FramePacket`s, since a packet is the draw list. Ticket 12: when `FramePacket` gains a draw list (quads), keep the recorded value immutable or copy it, because tests read `RecordingGpuBackend.Frames` after later frames ran. Assert on quads through `gpu.Frames`.
- Golden images: 8-bit RGBA PNGs (a small codec in `Png.cs`, no package) under `tests/Gooey.Tests/Golden/`, copied to the test output. A mismatch or a missing reference writes `<name>.actual.png` and `<name>.diff.png` to `bin/.../golden-failures/`, which CI uploads as an artifact on failure. Accept a new look by reviewing the actual image and copying it over the reference. Ticket 13 (text) will likely need `tolerance:` (per channel); render on WARP so the reference is the same on every machine.
- CI: the idle-window budget (`WarpRenderingTests.An_idle_window_presents_no_frames`) and the golden image of the cleared window run in the normal test step.
- Frame Queue hook (ticket 03): `Window` uses `FrameQueue.Current` or creates one (and disposes it with the window), exposes it as `window.FrameQueue`, and drains it at the start of every `OnFrameRequested`, before checking whether the frame is invalid. A queued write does not request a frame yet; the first Signal-bound Element must wake the window, for example by having the Frame Queue call `IPlatformWindow.RequestFrame` when the first write of a frame is queued, which needs a change in `FrameQueue.cs`.
- Ticket 14 (cold start): `HeadlessWindow.OpenOnWarp` never creates a swap chain, so it cannot measure the 5 to 8 s `CreateSwapChainForHwnd` seen on the development machine; measure cold start with the real `Win32Platform`. Creating a WARP device takes about 100 ms here.
