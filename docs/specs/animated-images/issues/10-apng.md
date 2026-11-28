# 10: Play animated PNG (APNG)

Status: ready-for-agent
Type: task
Blocked by: 04

**What to build:** an APNG decoder behind the decoder interface from ticket 01, so the Animated Image Component plays APNG files exactly as it plays GIFs, with the same playback, sharing, budget and accessibility rules.

- [ ] APNG frames, disposal and blend operations, delays and loop count decode correctly, checked with golden frames.
- [ ] The decoder enforces the same untrusted-input limits as the GIF decoder and is added to the CI fuzzer.
- [ ] An Animated Image plays an APNG with no format-specific code outside the decoder.
- [ ] Decoding after setup allocates 0 bytes.
