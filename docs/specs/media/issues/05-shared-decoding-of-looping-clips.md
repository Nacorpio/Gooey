# 05: Shared decoding of muted looping clips

Status: ready-for-agent
Type: task
Blocked by: 04

**What to build:** muted looping Videos with the same Media Source share one decode, so a popular reaction clip repeated across a chat costs one decoder.

- [ ] Muted looping Videos with the same Media Source draw from one decode and show the same frame at the same time.
- [ ] A shared decode counts once against the decoder budget.
- [ ] Unmuting, seeking or pausing one Video detaches it into its own decode without disturbing the others.
- [ ] The shared decode stops when the last Video using it leaves the view.
