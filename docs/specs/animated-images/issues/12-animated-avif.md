# 12: Play animated AVIF through the platform decoder

Status: ready-for-agent
Type: task
Blocked by: 04

**What to build:** animated AVIF playback through the platform's decoder (Windows Imaging Component, the fallback for formats Gooey does not decode itself), behind the decoder interface from ticket 01, so the Animated Image Component plays AVIF files like GIFs.

- [ ] A platform-backed decoder implements the decoder interface and plays animated AVIF.
- [ ] When the platform lacks an AVIF codec, the Animated Image reports that clearly instead of failing silently.
- [ ] The untrusted-input limits from ticket 01 still apply to dimensions, frame count and decoded bytes.
- [ ] An Animated Image plays an animated AVIF with no format-specific code outside the decoder.
