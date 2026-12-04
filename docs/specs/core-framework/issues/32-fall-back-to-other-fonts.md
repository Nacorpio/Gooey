# 32: Fall back to other fonts

Status: ready-for-agent
Type: task
Blocked by: None (can start immediately)

**What to build:** characters the chosen font lacks, such as CJK and symbols, are drawn from fallback fonts that Gooey resolves from the operating system's font list (ADR-0020).

- [ ] A Text with characters missing from its font draws them from fallback fonts, on a shared baseline.
- [ ] The fallback chain is resolved by Gooey and can be replaced by an app.
- [ ] Lines are measured and placed correctly when they mix fonts.
- [ ] Text that needs no fallback costs no more than before: the token stream gates still pass.
- [ ] Reshaping unchanged mixed text allocates 0 bytes once the fonts are found.
- [ ] Tests assert glyph runs on the recording backend with a fake font system, and golden images cover CJK and symbols.
- [ ] The guides in `docs/humans/` describe fallback.
