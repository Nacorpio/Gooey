# 11: Play animated WebP

Status: ready-for-agent
Type: task
Blocked by: 04

**What to build:** an animated WebP decoder behind the decoder interface from ticket 01, so the Animated Image Component plays animated WebP files exactly as it plays GIFs.

- [ ] Animated WebP frames (lossy and lossless), alpha, blending, disposal, delays and loop count decode correctly, checked with golden frames.
- [ ] The decoder enforces the same untrusted-input limits as the GIF decoder and is added to the CI fuzzer.
- [ ] Whether to decode WebP in Gooey or through the platform is decided and recorded in this file before implementation, respecting the spec's rule of avoiding third-party image libraries.
- [ ] An Animated Image plays an animated WebP with no format-specific code outside the decoder.
