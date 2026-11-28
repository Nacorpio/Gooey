# 05: CLDR relative-time asset and formatter

Status: ready-for-agent
Type: task
Blocked by: none

**What to build:** relative-time text such as "5 min ago" can be formatted in any CLDR language, from data that loads only when first needed.

- [ ] A build step compiles CLDR relative-time patterns and plural rules into one binary asset, pinned to one CLDR version.
- [ ] The asset loads the first time it is needed, never at startup.
- [ ] A formatter turns a `TimeSpan` and a culture into text, choosing the unit by threshold Tokens (for example, minutes from 45 seconds), and switches to an absolute date past a cutoff Token (7 days by default).
- [ ] Formatting writes into a caller's buffer and allocates nothing after the asset is loaded.
- [ ] Unit tests cover plurals for English, Polish, Arabic and Russian, each threshold, and the cutoff.
