# 06: Clip paths

Status: ready-for-agent
Type: task
Blocked by: 03

**What to build:** any Element clipped by a path, as CSS `clip-path` does (ADR-0019).

- [ ] A Style can clip an Element and its descendants by a `Path`, with antialiased edges.
- [ ] Clips nest, and a clip path inside a rounded-corner clip combines correctly.
- [ ] Hit testing respects the clip: a pointer outside the path does not reach the Element.
- [ ] The recording backend shows clip pushes and pops.
- [ ] Golden images cover a single clip, nested clips and an animated child inside a clip.
