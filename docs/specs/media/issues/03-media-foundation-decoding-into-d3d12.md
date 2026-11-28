# 03: Media Foundation hardware decoding into Direct3D 12

Status: ready-for-agent
Type: task
Blocked by: 01, 02

**What to build:** `Gooey.Media.Windows`, which decodes real video files with hardware acceleration and hands frames to the Direct3D 12 renderer without copying them.

- [ ] Decoding uses the Media Foundation Source Reader with DXVA on a Direct3D 11 device created on the same adapter as the renderer.
- [ ] Decoded frames are written into textures shared between Direct3D 11 and Direct3D 12; the render thread opens them in Direct3D 12 and draws them, ordered by a shared fence, with no copy per frame.
- [ ] Media Foundation callbacks are hand-built COM objects with `[UnmanagedCallersOnly]` entry points; no exception escapes a callback, and the NativeAOT smoke app plays a clip.
- [ ] An integration test plays a small H.264 file through the real pipeline: in CI if ticket 01 found an H.264 decoder there, otherwise on the reference machine.
- [ ] DXVA decoding and the shared-texture path are verified on the reference machine, with the frame time of a playing 1080p clip recorded.
