# 24: Position Elements relative to their parent

Status: resolved
Type: task
Blocked by: None (can start immediately)

**What to build:** an app places an Element from the top-left corner of its parent, so moving a parent moves everything inside it. This is the change that makes layout easy: positions are measured from the client area today.

- [x] An Element's position is measured from the top-left corner of its parent, and a child of the window from the client area.
- [x] Moving a parent moves its whole subtree on screen without running any Component again and without shaping any Text again.
- [x] Damage covers where the moved subtree was and where it is now, and nothing else.
- [x] A caller can read where an Element is within the window.
- [x] A frame that moves one subtree on a dense window allocates 0 bytes.
- [x] Existing tests, the token stream Scenario, the smoke app and the guides in `docs/humans/` follow the new rule.

## Comments

- An Element's position is measured from the top-left corner of its parent, and a child of the window is placed from the client area. This changes the meaning of `Box.Bounds`, `Text.Origin`, `Text.Bounds` and the arguments of `AddBox` and `AddText`. Frame packets and Damage stay in window coordinates, so no backend changed.
- New public API: `Element.Position` (get and set, which is how a Group is moved) and `WindowPosition` on `Element`, `Box`, `Text` and, since the merge with ticket 31, `Image`. It is correct as soon as something changes, before a frame draws it, and allocates nothing.
- The Element store keeps only the position relative to the parent. Writing the draw list walks parents before children and damages any Element found somewhere else than in the last draw list, so moving a parent needs no walk of its subtree. The sums are made in double precision, so `WindowPosition` and the draw list agree exactly.
- For ticket 25: layout can write relative positions and leave the draw walk as it is. Positions are still physical x and y; nothing about logical start and end is built, and a parent does not clip.
- Not covered: Hot Reload does not keep a position that a caller set on the root of a Component it mounts again. `Element.Position` has no generated Bind method; `Element.Bind` can be used for it.
- After tickets 24, 31 and 32 were merged: 438 tests pass, the style check passes, the NativeAOT smoke app and the Hot Reload trim check pass, and on the reference machine the token stream Scenario measured 2.034 ms (base `a31e12d` 2.011 ms, gate 101,424 bytes unchanged) and the cold start 340.5 ms (base 336.9 ms). CI has not run on the merge yet.
