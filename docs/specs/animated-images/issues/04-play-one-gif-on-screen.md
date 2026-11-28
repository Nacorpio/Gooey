# 04: Play one GIF on screen

Status: ready-for-agent
Type: task
Blocked by: 02, and the core quad renderer (ADR-0002), the Animation Clock (ADR-0009) and the On Demand frame loop (ADR-0007), which are not yet tracked as issues

**What to build:** the Animated Image Component. An app shows a GIF with it and the GIF plays at the right speed, looping as encoded. This is the first ticket a user can see.

- [ ] An Animated Image takes an image source and alternative text, as in the spec's API sketch.
- [ ] Decoded frames are uploaded to the GPU (a texture array or atlas pages), and a playing GIF draws as one textured quad per frame with no CPU copying.
- [ ] Frame advance is an Animation on the window's Animation Clock, so pausing, slowing and stepping the clock affects the GIF.
- [ ] The frame loop stays in On Demand mode and wakes when the next GIF frame is due; several GIFs share one wake-up and never switch the loop to Continuous.
- [ ] Tests step the clock frame by frame and check which frame is shown.
- [ ] Playing a GIF allocates 0 bytes per frame.
