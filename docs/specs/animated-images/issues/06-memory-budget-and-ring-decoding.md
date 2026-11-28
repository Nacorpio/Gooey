# 06: Per-window memory budget with ring decoding

Status: ready-for-agent
Type: task
Blocked by: 05

**What to build:** a memory budget per window for decoded frames. Small GIFs keep all frames decoded; large GIFs keep only a ring of frames decoded ahead on a background thread, so a window full of large GIFs stays within its budget.

- [ ] The budget is a Token, so apps and Themes can tune it.
- [ ] Below a size threshold a GIF keeps all frames; above it, a ring of a few frames is decoded ahead on a background thread.
- [ ] A ring-decoded GIF plays without missed frames at its encoded speed.
- [ ] Decoded-frame memory stays under the budget with many large GIFs playing, checked by a test.
- [ ] The choice between full and ring decoding belongs to the cache policy from ticket 05, so apps can replace it.
