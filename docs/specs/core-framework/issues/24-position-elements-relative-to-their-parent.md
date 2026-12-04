# 24: Position Elements relative to their parent

Status: ready-for-agent
Type: task
Blocked by: None (can start immediately)

**What to build:** an app places an Element from the top-left corner of its parent, so moving a parent moves everything inside it. This is the change that makes layout easy: positions are measured from the client area today.

- [ ] An Element's position is measured from the top-left corner of its parent, and a child of the window from the client area.
- [ ] Moving a parent moves its whole subtree on screen without running any Component again and without shaping any Text again.
- [ ] Damage covers where the moved subtree was and where it is now, and nothing else.
- [ ] A caller can read where an Element is within the window.
- [ ] A frame that moves one subtree on a dense window allocates 0 bytes.
- [ ] Existing tests, the token stream Scenario, the smoke app and the guides in `docs/humans/` follow the new rule.
