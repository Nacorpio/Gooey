# 02: Video tracer on a synthetic decoder

Status: ready-for-agent
Type: task
Blocked by: core-framework 21 (Animation Clock wake-ups), and core-framework M3 (texture upload)

**What to build:** the `Gooey.Media` package and a Video Component that plays frames from a decoder, proven end to end with a synthetic decoder before any real codec exists.

- [ ] `Gooey.Media` depends on `Gooey` and declares the public `IVideoDecoder` and `IMediaByteSource` Strategies; a file Media Source ships with it.
- [ ] A synthetic decoder in `Gooey.Testing` produces numbered color frames at a chosen rate.
- [ ] Video draws each frame as one textured quad; the recording backend shows exactly which frame is drawn when.
- [ ] The frame loop stays in On Demand mode: a playing Video schedules a wake-up on the Animation Clock when its next frame is due, and an idle or paused Video draws no frames.
- [ ] Muted clips loop by default; stepping the Animation Clock steps playback deterministically.
- [ ] A Poster Frame shows while the Video is not playing, from the app or from the first decoded frame.
- [ ] Playback allocates 0 bytes per frame once started.
