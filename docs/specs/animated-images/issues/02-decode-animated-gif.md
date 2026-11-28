# 02: Decode a multi-frame GIF as a timed frame sequence

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** the decoder produces every frame of an animated GIF, composited the way browsers show it, together with each frame's delay and the loop count. Playback (ticket 04) consumes this sequence without knowing anything about GIF.

- [ ] Frame disposal methods none, background and previous composite correctly.
- [ ] The loop count is read from the NETSCAPE extension; a GIF without it plays once.
- [ ] Delays below 20 ms are treated as 100 ms, as Chromium and Firefox do.
- [ ] A frame-count limit joins the limits from ticket 01.
- [ ] Golden-frame tests compare every composited frame with browser output for GIFs that use each disposal method.
- [ ] Decoding frames after setup still allocates 0 bytes.
