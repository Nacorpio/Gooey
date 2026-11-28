# 02: The `Path` API

Status: ready-for-agent
Type: task
Blocked by: core-framework M1

**What to build:** the public geometry and paint types every path feature builds on. This ticket needs no renderer approach, so it can start before the probe finishes.

- [ ] `Path` is an immutable geometry type with move, line, quadratic and cubic Bézier, arc and close, and bounds.
- [ ] A reusable builder creates paths and allocates nothing after warm-up; an allocation test checks it.
- [ ] Paints: solid color, and linear and radial gradients with pad, repeat and reflect spread, shared with ADR-0019 gradients.
- [ ] Fill rules (non-zero, even-odd) and stroke settings (width, caps, joins, miter limit, dash array and offset) are value types.
- [ ] Every public member has XML documentation and examples, as `AGENTS.md` requires.
- [ ] Tests cover bounds, arcs converted to Béziers, and builder reuse.
