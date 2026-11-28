# 04: Skeleton timing and Component skeletons

Status: ready-for-agent
Type: task
Blocked by: 03, and identity-and-reactions 01 (Avatar)

**What to build:** skeletons never flash on fast loads, never flicker on slow ones, and match the real layout because Components provide them.

- [ ] A skeleton appears only after a show delay (a Token, 300 ms by default) and, once shown, stays for a minimum time (a Token, 500 ms by default).
- [ ] Components can declare a skeleton Visual; the Avatar's is the first.
- [ ] Replacing a skeleton with content keeps the layout in place where the sizes match.
- [ ] Tests step the Animation Clock through fast, borderline and slow loads, and check the Avatar skeleton.
