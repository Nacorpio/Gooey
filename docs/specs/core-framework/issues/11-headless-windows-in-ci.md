# 11: Headless windows in CI

Status: ready-for-agent
Type: task
Blocked by: 10

**What to build:** tests open Gooey windows on CI runners that have no GPU, and assert on frames and pixels. This is the main test seam of the core: every later milestone tests through it.

- [ ] `Gooey.Testing` opens a window that renders through Direct3D 12 on the WARP software adapter, with no visible window required.
- [ ] A recording backend implements the GPU interface by capturing the frame packet's draw list, so tests can assert on it exactly without pixels.
- [ ] Tests can read the Frame Timeline: frames presented, frame times and allocations per frame.
- [ ] A golden-image helper compares a rendered frame with a stored reference, with a clear diff on failure.
- [ ] CI asserts the idle-window budget (0 frames presented while nothing changes) and a golden image of the cleared window.
