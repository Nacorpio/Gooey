# 05: Share decoded GIFs between Elements

Status: ready-for-agent
Type: task
Blocked by: 04

**What to build:** every Element showing the same GIF shares one decoded copy (Flyweight), so a reaction GIF repeated 50 times in a chat is decoded and uploaded once.

- [ ] Animated Images with the same source share one decoded frame set and one GPU copy.
- [ ] Each Element keeps its own playback position, so shared GIFs can be at different frames.
- [ ] The shared copy is released when the last Element using it goes away.
- [ ] The frame cache policy is a replaceable strategy with a public seam.
- [ ] A test shows that 50 Elements with one source cause one decode.
