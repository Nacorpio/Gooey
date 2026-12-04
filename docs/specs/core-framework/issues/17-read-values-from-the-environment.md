# 17: Read values from the Environment

Status: ready-for-agent
Type: task
Blocked by: 16

**What to build:** a Component reads values it needs, such as an app service or the Command registry, from the Environment instead of receiving them through every layer, and a subtree can provide its own value (ADR-0018). Themes themselves arrive in M5; this ticket delivers the mechanism they will use.

- [ ] A Component reads a value from the Environment by its type, through public API and without reflection.
- [ ] An app provides values when it creates a window, and a Component provides values to its subtree; the nearest provider wins, and sibling subtrees are not affected.
- [ ] The window provides its own services, including the Command registry.
- [ ] Reading a value that nothing provides fails with an error that names the type; a Component can also ask without failing.
- [ ] A value that changes over time is provided as a Signal, so only the Elements that read it update.
- [ ] Reading allocates nothing after the Component is mounted.
- [ ] A headless test replaces a service for one subtree and observes the difference in what is drawn.
- [ ] The guide on Elements and Components in `docs/humans/` explains the Environment.
