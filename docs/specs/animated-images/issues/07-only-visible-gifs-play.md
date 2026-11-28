# 07: Only visible GIFs play

Status: ready-for-agent
Type: task
Blocked by: 04, and core list virtualization (not yet tracked as an issue)

**What to build:** a GIF that is scrolled out of view or virtualized away pauses and uses no decode time, and resumes when it becomes visible again. When to play, loop and pause is a replaceable playback policy.

- [ ] A scrolled-out or virtualized Animated Image stops advancing frames and decoding.
- [ ] It resumes when it becomes visible again.
- [ ] The playback policy is a public, replaceable strategy, with built-in policies for playing when visible and playing only on hover.
- [ ] The loop setting supports playing as encoded, as in the spec's API sketch.
- [ ] Tests show that hidden GIFs cause no frame-loop wake-ups and no decode work.
