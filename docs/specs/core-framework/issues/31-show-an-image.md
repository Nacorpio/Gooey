# 31: Show an Image

Status: ready-for-agent
Type: task
Blocked by: None (can start immediately)

**What to build:** an app shows a picture as an Image Element: it is decoded, uploaded to the GPU once, and drawn as one textured quad.

- [ ] An Image Element takes pixels from the app or an encoded file, decoded through a replaceable platform seam.
- [ ] The same picture used by several Elements is uploaded once, and its GPU memory is released when the last one is gone.
- [ ] Drawing blends and scales correctly, with transparency and corner radii.
- [ ] The recording backend shows exactly which picture is drawn where, and golden images cover it on WARP.
- [ ] Replacing pixels of an uploaded picture is possible without a new upload of other pictures.
- [ ] Frames that draw unchanged Images allocate 0 bytes.
- [ ] The NativeAOT smoke app shows an Image, and the glossary and guides in `docs/humans/` describe it.
