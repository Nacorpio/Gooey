# 03: Text Matcher

Status: ready-for-agent
Type: task
Blocked by: None (can start immediately)

**What to build:** one way to match a query against text, shared by every Component that searches.

- [ ] `ITextMatcher` is a public Strategy in `Gooey.Components` that returns a score and match ranges.
- [ ] Built-in Substring, Word prefix and Fuzzy modes; Fuzzy scores word starts and consecutive characters higher.
- [ ] Case and diacritics are ignored by default through culture-aware folding.
- [ ] Table tests for each mode, a property test that every returned range matches the query, and an allocation test showing 0 bytes per candidate over 100,000 candidates.
