# 02: Read and write a Signal on the UI thread

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** an app holds a value in a Signal, reads it, writes it, and code that subscribed is notified when the value changes (ADR-0017). This is the base of every later binding between app state and Elements.

- [ ] A Signal holds a typed value that can be read and written.
- [ ] Subscribers are notified when a write changes the value, and not when a write stores an equal value.
- [ ] Unsubscribing stops notifications, and a dropped subscriber does not keep its target alive.
- [ ] Steady-state reads and writes allocate 0 bytes, checked by a test.
- [ ] Public API has XML documentation in the style of `AGENTS.md`, and tests go through the public API only.
