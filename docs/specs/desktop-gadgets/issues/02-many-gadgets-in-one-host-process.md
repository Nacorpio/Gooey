# 02: Many gadgets in one host process

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** an app or host runs many gadgets at once as windows of one process, and they cost nothing while nothing changes, so gadgets can run all day without draining battery.

- [ ] Gadgets are added and removed at runtime, each as a window of the one host process, sharing the GPU device, glyph atlas and caches.
- [ ] A Scenario runs 20 idle gadgets: 0 frames presented while nothing changes, and memory comparable to one small app, recorded in this file (ADR-0012).
- [ ] A gadget that updates once per second, such as a clock, presents one frame per second and wakes nothing else.
