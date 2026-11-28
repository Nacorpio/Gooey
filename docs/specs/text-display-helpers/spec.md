# Text display helpers: truncation, the Text Matcher, Highlighted Text, Truncated Text and Expandable Text

Status: ready-for-agent

Grilled with the author on 2026-11-28 in two rounds; every recommendation was accepted. This is category 19 of the Component categories in the components spec's Further Notes. It builds on the core framework spec (text layout, Animation Clock, Automation), ADR-0019 (CSS parity), ADR-0020 (HarfBuzz) and the components spec (Tooltip, Parts, Tokens).

## Problem Statement

Dense screens are full of text that does not fit and text that matches a search. The Command Palette and Autocomplete highlight matched characters, file lists show long paths, IDs and hashes overflow table cells, the Tool Call Card cuts long results with "show more", and the PDF Viewer highlights search hits. Each of these needs the same few things: an ellipsis in the right place, the full text when it is cut, matched characters drawn consistently, and a way to expand long text. Without shared helpers, each Component measures text twice, places the ellipsis differently, matches queries differently and breaks emoji or right-to-left text in its own way.

## Solution

- **In the core text layout**: CSS `text-overflow: ellipsis` and `line-clamp`, and a public **Truncation Strategy** (`ITruncationStrategy`) that runs in the layout pass, with End, Start, Middle and Path modes.
- **In `Gooey.Components`**:
  - **Text Matcher** (`ITextMatcher`): Substring, Word prefix and Fuzzy matching that ignores case and diacritics, returning a score and match ranges.
  - **Highlighted Text**: text with matched ranges drawn through a `Match` Part.
  - **Truncated Text**: text that shows its full content in a Tooltip only when it is truncated, and can keep the first match visible.
  - **Expandable Text**: text clamped to a number of lines with "Show more" and "Show less".

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. Truncation, matcher and Components | core text layout, components Waves 1 to 3 | `text-overflow`, `line-clamp`, `ITruncationStrategy` and its modes, `ITextMatcher`, Highlighted Text, Truncated Text, Expandable Text |
| 2. Adoption | Stage 1 | The Command Palette provider, Autocomplete, the Tree View filter, the Tool Call Card and the PDF Viewer search move onto these helpers, in their own specs' tickets |

Tickets are written for Stage 1 only.

## User Stories

### Truncation

1. As a user, I want long text to end with an ellipsis instead of being clipped mid-letter, so that I see that more exists.
2. As a user, I want long file paths to keep the file name and drop folders first, so that I recognize files in narrow columns.
3. As a user, I want long IDs and hashes truncated in the middle, so that I see both ends.
4. As a user, I want the full text in a Tooltip on hover and keyboard focus, but only when it is truncated, so that Tooltips never repeat what I already see.
5. As a user writing in Arabic or Hebrew, I want the ellipsis on the correct side, so that truncated text reads naturally.
6. As a user, I want emoji and accented letters never cut in half, so that truncated text never shows broken characters.
7. As an app developer, I want `text-overflow` and `line-clamp` to work as in CSS on every Text Element, so that I style truncation the way I know.

### Matching and highlighting

8. As a user, I want `gt` to find "Go To" and `btn` to find "Button", so that I find things with few keystrokes.
9. As a user, I want `e` to match `é`, so that accents never hide results.
10. As a user, I want matched characters drawn in color without the text shifting as I type, so that results stay readable.
11. As a user, I want a match in a truncated path to stay visible, so that I see why a result matched.
12. As an app developer, I want to pass my own match ranges from a server-side search, so that I highlight results I did not match myself.
13. As an app developer, I want every Component to match queries the same way, so that the palette, the autocomplete and the tree filter agree.

### Expanding

14. As a user, I want long text clamped to a few lines with "Show more", so that lists stay scannable.
15. As a user, I want an expanded item to stay expanded when I scroll away and back, so that virtualized lists remember my choice.

### Accessibility, contributors and performance

16. As a screen reader user, I want the full text of truncated text read aloud, and the number of matches announced, so that I never miss content.
17. As a contributor, I want truncation, matching and expansion tested through layout, scripted input and Automation, so that behavior is verified without test-only hooks.
18. As a user, I want filtering 100,000 items while I type to stay smooth at 0 bytes allocated per frame, so that search never stutters.

## Implementation Decisions

### Packages

- The core holds `text-overflow`, `line-clamp` and `ITruncationStrategy`, because every Text Element needs them during layout.
- `Gooey.Components` holds `ITextMatcher`, Highlighted Text, Truncated Text and Expandable Text. No new package.

### Truncation (core)

- `text-overflow: ellipsis` and `line-clamp` follow CSS (ADR-0019).
- `ITruncationStrategy` is a public Strategy that runs in the layout pass with the assigned width, so text is measured once and nothing is allocated per frame.
- Built-in modes:
  - **End** (the default).
  - **Start**.
  - **Middle**, for IDs and hashes.
  - **Path**, which keeps the file name and drops whole folders first, such as `C:\…\src\Button.cs`.
- Every mode cuts at grapheme cluster boundaries. The ellipsis follows the paragraph direction.
- Layout reports whether a Text Element is truncated, as a Signal that Components can read.

### Text Matcher

- `ITextMatcher` is a public Strategy that returns a score and the match ranges for a query and a candidate.
- Built-in modes:
  - **Substring**.
  - **Word prefix**: `gt` matches **G**o **T**o.
  - **Fuzzy**: an in-order match of the query's characters, with fzf-style scoring that prefers word starts and consecutive characters.
- Case and diacritics are ignored by default, through culture-aware folding.
- Matching allocates nothing per candidate.
- The Command Palette's built-in provider, Autocomplete and the Tree View filter use it in Stage 2.

### Highlighted Text

- Input is either a query with an `ITextMatcher`, or precomputed ranges, such as from a server-side search or the PDF Viewer.
- Ranges are UTF-16 offsets that the Component snaps to grapheme boundaries.
- Matches draw through a `Match` Part with a color and a background Token, so glyphs are not reshaped and the text does not shift as the user types. A Theme can choose bold through the Part.
- Automation exposes the matches as a text attribute and reports the match count.

### Truncated Text

- A thin Component over a Text Element with a Truncation Strategy.
- The full text shows in a Tooltip on hover and keyboard focus only when the text is truncated.
- **Keep Match Visible**: with Highlighted Text, the Truncation Strategy moves the ellipsis so that the first match stays visible, such as `…\deep\folder\Button.cs` for the query "Button". It is the default in the Command Palette and Autocomplete.
- Automation always exposes the full text.

### Expandable Text

- Clamped to N lines, where N is a Token with a default of 3.
- The "Show more" toggle appears only when the text is clamped.
- Expanding and collapsing animate the height on the Animation Clock; Reduced Motion turns the animation off.
- The expanded state is a bindable Signal. In virtualized lists, it is stored by item key, not by Element, so recycled rows never show the wrong state.
- Automation exposes the ExpandCollapse pattern.

### Glossary

- `CONTEXT.md` gains a Text display section with Truncation Strategy, Text Matcher, Highlighted Text, Truncated Text and Expandable Text.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: the laid-out text, the truncated flag, match ranges and scores, drawn pixels, Automation values and allocations.
- **Truncation tests** through layout in the headless window: each mode at several widths, grapheme clusters (emoji sequences, combining marks), right-to-left text and Keep Match Visible.
- **Matcher tests**: table tests for each mode, case and diacritic folding, a property test that every returned range matches the query, and an allocation test over 100,000 candidates.
- **Scripted Input Events** for the Tooltip on hover and focus and for the Expandable Text toggle, with the Animation Clock stepped by hand.
- **The headless window in `Gooey.Testing`**, with golden images (WARP) at each Density, light, dark, high contrast and right-to-left, and Automation assertions on the full text, the match attribute and ExpandCollapse.
- **Scenarios** (ADR-0012), each at a p99 frame time under 8 ms and 0 bytes allocated per frame after warm-up:
  - Typing a query that filters and highlights 100,000 items in a virtualized list with Fuzzy matching.
  - Resizing a window with 10,000 rows of Middle- and Path-truncated text.
  - Expanding and collapsing 50 Expandable Texts in a Chat List while it scrolls.
- **No test-only hooks.**

## Out of Scope

- Regular-expression search: the Find and Replace Bar (`docs/specs/code-and-text-views/spec.md`).
- Full-text search indexes: the app's.
- Text that shrinks its font to fit: a possible later Truncation Strategy.

## Further Notes

- Stage 1 is ticketed under `issues/`; Stage 2 lives in the tickets of the specs that adopt these helpers.
