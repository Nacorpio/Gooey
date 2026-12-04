# 32: Fall back to other fonts

Status: resolved
Type: task
Blocked by: None (can start immediately)

**What to build:** characters the chosen font lacks, such as CJK and symbols, are drawn from fallback fonts that Gooey resolves from the operating system's font list (ADR-0020).

- [x] A Text with characters missing from its font draws them from fallback fonts, on a shared baseline.
- [x] The fallback chain is resolved by Gooey and can be replaced by an app.
- [x] Lines are measured and placed correctly when they mix fonts.
- [x] Text that needs no fallback costs no more than before: the token stream gates still pass.
- [x] Reshaping unchanged mixed text allocates 0 bytes once the fonts are found.
- [x] Tests assert glyph runs on the recording backend with a fake font system, and golden images cover CJK and symbols.
- [x] The guides in `docs/humans/` describe fallback.

## Comments

- A line is first shaped whole with its own font, and only when that leaves a missing glyph is it split into grapheme clusters, each drawn by the first font that has all of it. Adjacent clusters of one font become a Glyph Run on a shared baseline, and the line is as tall as the tallest ascender and deepest descender used.
- Apps replace the chain through `Window.FontFallback`, with another `FontFallbackChain` or their own `IFontFallbackStrategy`. `IFontSystem` gained `HasGlyph`. A window keeps the face found for each character.
- The golden image `text-fallback.png` depends on Segoe UI, Microsoft YaHei and Segoe UI Symbol, and the test of the default chain also on Malgun Gothic. Whether the CI runner draws it within tolerance is not known yet.
- Left for later: color emoji (ticket 33), which needs emoji-presentation clusters to prefer the emoji font even when Segoe UI Symbol or the Text's own font has the character; bidirectional text; ordering Han fonts by language, as the default gives Simplified Chinese forms; and eviction from the Glyph Atlas (ticket 34), which CJK text can now fill much sooner.
- After tickets 24, 31 and 32 were merged: 438 tests pass, the style check passes, the NativeAOT smoke app and the Hot Reload trim check pass, and on the reference machine the token stream Scenario measured 2.034 ms (base `a31e12d` 2.011 ms, gate 101,424 bytes unchanged) and the cold start 340.5 ms (base 336.9 ms). CI has not run on the merge yet.
