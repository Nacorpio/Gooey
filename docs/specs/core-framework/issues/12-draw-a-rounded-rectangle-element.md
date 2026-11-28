# 12: Draw a rounded rectangle Element

Status: ready-for-agent
Type: task
Blocked by: 11

**What to build:** an app adds a rectangle Element with a fill color and corner radius, and it appears in the window. This brings in the Element store (ADR-0003) and the quad renderer (ADR-0002), using the Chat List spike's shaders and storage layout as a primary source.

- [ ] Elements are stored as structs in contiguous arrays and addressed by integer ID, hidden behind a public API.
- [ ] Rectangles draw as instanced quads with an SDF shader, with antialiased rounded corners.
- [ ] Changing the rectangle's color presents one frame; nothing else presents frames.
- [ ] A golden image on WARP and an exact draw-list assertion on the recording backend both pass.
- [ ] Frames allocate 0 bytes once the Element exists.
