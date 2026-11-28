# 04: Tool registry

Status: ready-for-agent
Type: task
Blocked by: components Wave 1

**What to build:** apps register tools that behave like built-in ones, and exactly one is active.

- [ ] An open Tool registry in `Gooey.Components`: a name, an icon, a single-key shortcut and an optional flyout group.
- [ ] Shortcut conflicts between Tools are reported.
- [ ] The active Tool is a Signal; `tool.select` is a Command with a generated schema.
- [ ] Tests cover registration, conflict reports and selection through the Command.
