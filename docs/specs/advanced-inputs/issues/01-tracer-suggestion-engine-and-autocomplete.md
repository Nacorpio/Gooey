# 01: Tracer: the suggestion engine and Autocomplete

Status: ready-for-agent
Type: task
Blocked by: components Wave 2 (Text Box), and core-framework M8 (Overlays), not yet ticketed

**What to build:** a Text Box with Autocomplete shows suggestions from the app's source as the user types, and never shows results for an older query.

- [ ] `ISuggestionSource` is a public Strategy, synchronous or asynchronous.
- [ ] Requests are cancelled when the input changes, run after a debounce set by a Token, and responses that do not match the current query are dropped.
- [ ] Suggestions show in a virtualized list in an Overlay, with highlighted matches, groups and a loading row.
- [ ] Up and Down move, Enter or Tab accepts, Esc closes.
- [ ] Tests use a fake source that is slow, failing and answers out of order, with the Animation Clock driving the debounce.
