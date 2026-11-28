# 05: Live resize without stale frames

Status: ready-for-agent
Type: task
Blocked by: 02, and core-framework 10 (window clears on the render thread)

**What to build:** while the user drags a border, the content follows the window with no stretched or stale picture.

- [ ] Windows use `WS_EX_NOREDIRECTIONBITMAP` with a flip-model swap chain.
- [ ] During the modal size loop, the render thread draws each new size and presents in step with it.
- [ ] A Scenario (ADR-0012) drives a scripted resize and counts stale frames, with a budget of 0, and checks 0 bytes allocated per frame afterwards.
- [ ] Resizing between the 144 Hz and 60 Hz monitors is checked on the reference machine.
