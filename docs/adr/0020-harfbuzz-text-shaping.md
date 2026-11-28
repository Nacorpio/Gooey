---
status: accepted
---

# Text is shaped with HarfBuzz on every platform

Gooey shapes text with HarfBuzz (through HarfBuzzSharp) on every platform, instead of each platform's own text engine (DirectWrite, Core Text, Pango). Text then lays out identically everywhere, which keeps screenshots, tests and Flight Recorder dumps comparable across platforms, and HarfBuzz's output feeds Gooey's own glyph atlas (ADR-0002) directly. The operating system is still used for font discovery, fallback fonts and input method editors (IME).

## Consequences

- HarfBuzzSharp is a native dependency, so it needs a NativeAOT probe like the UnitsNet one before it is relied on: `docs/specs/architecture-spikes/issues/02-harfbuzz-nativeaot-probe.md`.
- Shaped text runs are cached (ADR-0011 tracks the hit rate), so streaming a response reshapes only the paragraph that changed.
- Font fallback chains, for example for emoji and CJK characters, are resolved by Gooey from the operating system's font list, so the same fallback order applies on every platform that has the same fonts.
