# Confirm that HarfBuzzSharp works under NativeAOT

Status: ready-for-agent
Type: research

ADR-0020 makes HarfBuzz, through HarfBuzzSharp, Gooey's text shaper on every platform. HarfBuzzSharp loads a native library, so it must be confirmed to work in a NativeAOT app before Gooey depends on it, in the same way as the UnitsNet probe (`.scratch/unitsnet-extension/issues/01-unitsnet-nativeaot-probe.md`).

## Task

Create a throwaway console app outside the Gooey repo, targeting net11.0 with `PublishAot` enabled and the latest HarfBuzzSharp package. In it, shape and print the glyph IDs and advances for:

- plain Latin text (`Hello, world`);
- Latin with ligatures and kerning in a font that has them (for example `office`, `AV`);
- Arabic (`مرحبا`), which needs right-to-left shaping and joining;
- an emoji sequence with a zero-width joiner (`👩‍💻`);
- a combining mark (`é` written as `e` plus U+0301).

Use a system font found by path. Publish with NativeAOT for `win-x64` and run the published executable.

## Done when

- The results are recorded under `## Answer` in this file: every trim or AOT warning from the publish, verbatim (with `-p:TrimmerSingleWarn=false`), how the native library was found and loaded, and whether each case gave the same glyphs and advances as on the normal runtime.
- The answer ends with a recommendation: use HarfBuzzSharp as is, use it with specific workarounds, or reconsider ADR-0020.
