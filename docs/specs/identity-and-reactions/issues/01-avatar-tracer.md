# 01: Avatar tracer

Status: ready-for-agent
Type: task
Blocked by: components Wave 1, and core-framework M3 (Images), not yet ticketed

**What to build:** an app shows a person as an Avatar: their picture when there is one, otherwise their initials on a stable color.

- [ ] The Avatar shows an image from the app's Image Source, or initials when there is none.
- [ ] Initials are up to two grapheme clusters from the first and last words of the name; a name that starts with an emoji uses the emoji; scripts without case or word breaks use the first grapheme.
- [ ] The fallback color comes from a Token palette by a stable hash of the person's ID, and the initials color passes a contrast check against it.
- [ ] Shape (circle or rounded square) and a size ramp from 16 to 96 device-independent pixels are Tokens, and follow Density and UI Scale.
- [ ] Unit tests cover initials for emoji, combining marks, CJK, Arabic, Hebrew, single-word and empty names, and the hash is stable across runs.
- [ ] Golden images cover each size and shape with an image and with initials.
