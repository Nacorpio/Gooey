# Confirm that HarfBuzzSharp works under NativeAOT

Status: resolved
Type: research

ADR-0020 makes HarfBuzz, through HarfBuzzSharp, Gooey's text shaper on every platform. HarfBuzzSharp loads a native library, so it must be confirmed to work in a NativeAOT app before Gooey depends on it, in the same way as the UnitsNet probe (`docs/specs/unitsnet-extension/issues/01-unitsnet-nativeaot-probe.md`).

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

## Answer

Probed on 2026-11-28 with HarfBuzzSharp 15.0.0 (the latest release on NuGet, which brings `HarfBuzzSharp.NativeAssets.Win32` and `HarfBuzzSharp.NativeAssets.macOS` 15.0.0), .NET SDK 11.0.100-rc.1.26425.128 (a release candidate, not GA), `win-x64`, `PublishAot=true`. The probe was a throwaway console app outside the repo, using the system fonts Segoe UI, Calibri and Segoe UI Emoji.

**Result: HarfBuzzSharp works under NativeAOT, with no trim or AOT warnings.** All 9 checks passed in the published executable (`IsDynamicCodeSupported` was `false`, so it really ran as NativeAOT), and the output was identical, line for line, to the normal runtime.

| Case | Font | Result on both runtimes |
| --- | --- | --- |
| Native library version | | 15.0.0 |
| `Hello, world` | Segoe UI | 12 characters, 12 glyphs, left to right, Latin |
| `office` | Calibri | 6 characters, 4 glyphs: `ffi` became one ligature glyph (312) covering clusters 1 to 3 |
| `AV` | Calibri | kerned: the advance of `A` is 1096 before `V`, against 1185 when shaped alone |
| `مرحبا` | Segoe UI | right to left, Arabic script, 5 glyphs with clusters in reverse order (4 to 0) and contextual letter forms |
| `👩‍💻` (with zero-width joiner) | Segoe UI Emoji | 5 UTF-16 characters, 1 glyph |
| `e` + U+0301 | Segoe UI | 1 glyph, the same glyph (112) and advance as precomposed `é` |

### Publish warnings, verbatim

With `-p:TrimmerSingleWarn=false`, HarfBuzzSharp produced **no** trim or AOT warnings. The only warning was about the RC1 compiler package, not HarfBuzzSharp:

```
warning NU1903: Package 'Microsoft.DotNet.ILCompiler' 11.0.0-rc.1.26425.128 has a known high severity vulnerability, https://github.com/advisories/GHSA-p3jp-9v83-76w9
```

### How the native library is found and loaded

- The native library is **not** linked into the executable. The publish output is `HarfBuzzProbe.exe` (1.27 MB) plus `libHarfBuzzSharp.dll` (2.52 MB), which must ship next to it.
- Windows looks for `libHarfBuzzSharp.dll` with the normal DLL search order: the application folder first, then the folders on `PATH`.
- **Finding: without its own DLL, the app silently loaded a different HarfBuzz.** With `libHarfBuzzSharp.dll` removed from the publish folder, the executable still ran and passed every check, but reported native version **8.3.1** instead of 15.0.0. On this machine two other programs put a `libHarfBuzzSharp.dll` on `PATH`: UniGetUI (`C:\Users\Black\AppData\Local\Programs\UniGetUI`) and Git for Windows (`C:\Program Files\Git\mingw64\bin`). The shaping results happened to be identical for these cases, but HarfBuzzSharp 15's managed code calling an older native library can fail on any function that the older version does not have, and the failure would depend on what else the user has installed.

### Recommendation

**Use HarfBuzzSharp as is, with one workaround for loading.** ADR-0020 stands.

1. `Gooey`'s text layer loads `libHarfBuzzSharp` explicitly from the application's own folder, through `NativeLibrary.SetDllImportResolver` (or `DefaultDllImportSearchPaths` limited to the assembly directory), so a copy on `PATH` is never used.
2. At startup it checks the loaded version with `hb_version_atleast` against the version Gooey was built with, and fails with a clear message naming the expected version and the file it found, instead of failing later inside text shaping.
3. Gooey's packaging (ADR-0021) must ship `libHarfBuzzSharp` next to the app for every platform; the smoke test in CI should run the published app from a folder without other copies on `PATH`. The native package also copies a 29 MB `libHarfBuzzSharp.pdb` into the publish folder, which release builds should leave out.
4. Investigate statically linking HarfBuzz into the NativeAOT executable (`DirectPInvoke` with a static library) as a later improvement: one file to ship and no search order at all. The NuGet packages contain only DLLs (for `win-x64`, `win-x86` and `win-arm64`, checked), no static library, so this needs a HarfBuzz build of our own.
5. Run this probe again on the .NET 11 GA SDK.