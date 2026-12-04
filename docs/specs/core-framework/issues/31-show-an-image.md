# 31: Show an Image

Status: resolved
Type: task
Blocked by: None (can start immediately)

**What to build:** an app shows a picture as an Image Element: it is decoded, uploaded to the GPU once, and drawn as one textured quad.

- [x] An Image Element takes pixels from the app or an encoded file, decoded through a replaceable platform seam.
- [x] The same picture used by several Elements is uploaded once, and its GPU memory is released when the last one is gone.
- [x] Drawing blends and scales correctly, with transparency and corner radii.
- [x] The recording backend shows exactly which picture is drawn where, and golden images cover it on WARP.
- [x] Replacing pixels of an uploaded picture is possible without a new upload of other pictures.
- [x] Frames that draw unchanged Images allocate 0 bytes.
- [x] The NativeAOT smoke app shows an Image, and the glossary and guides in `docs/humans/` describe it.

## Comments

- A `Picture` holds pixels, given by the app or decoded from an encoded file by an `IPictureDecoder`, which the platform provides (Windows Imaging Component on Windows) and an app can replace through its platform or the Environment. An `Image` is the Element that draws it. `IPlatform.PictureDecoder` is a required new member.
- Direct3D 12 keeps one texture per Picture in each window, uploads it when an Image of it is first drawn, and releases it with the last such Image. `Picture.SetPixels` replaces the pixels from any thread, uploads that Picture alone and allocates nothing once under way. `FrameRecord.Pictures` reports uploads and texture memory.
- Merging with ticket 24: Images are placed from their parent. A test of a nested Image was seen failing before the Image quad used the window position. `Image.WindowPosition` was added, and one Image test got new expected positions.
- Left for later: a source rectangle on Image (needed for atlas pages), EXIF orientation, color profiles and further frames of multi-frame files. A frame that releases a texture waits for earlier frames on the GPU. The swap chain path is covered by the smoke app only, not by pixel tests.
- After tickets 24, 31 and 32 were merged: 438 tests pass, the style check passes, the NativeAOT smoke app and the Hot Reload trim check pass, and on the reference machine the token stream Scenario measured 2.034 ms (base `a31e12d` 2.011 ms, gate 101,424 bytes unchanged) and the cold start 340.5 ms (base 336.9 ms). CI has not run on the merge yet.
