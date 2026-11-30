# 07: Provenance of registrations

Status: ready-for-agent
Type: task
Blocked by: 03, 04

**What to build:** every registry entry records which Extension contributed or replaced it, and the app lists its loaded Extensions.

- [ ] Each Command and Key Binding entry exposes the Extension Id that contributed it, and the one that replaced it, if any.
- [ ] The built app exposes the ordered list of loaded Extensions, including those added as dependencies.
- [ ] Provenance is recorded at startup only and adds nothing per frame.
- [ ] The developer-tools and element-reviewer specs read it through this public API.
