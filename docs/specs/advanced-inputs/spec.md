# Advanced inputs: suggestions, chips, segmented input and specialized value inputs

Status: ready-for-agent

Grilled with the author on 2026-11-28 in one round, after the author accepted fourteen suggested additions to the category; every recommendation was accepted. This is the seventh Component category spec written from the list in the components spec's Further Notes (number 6 there). It builds on the components spec (Text Box, Number Box, Slider, Select and Overlays), the forms-and-flows spec (Fields and Validators), the identity-and-reactions spec (shortcode data, Reaction Chips), the commands-and-menus spec (Key Binding text), the unitsnet-extension spec (generic value input Behaviors) and the data-views spec (filters).

## Problem Statement

The basic inputs in components Waves 1 and 2 cover typing text and numbers, picking from a list and sliding a value. Real apps need more: search with suggestions, mentions and emoji shortcodes while typing, recipients as removable chips, passwords with a caps-lock warning, one-time codes split into boxes, phone numbers and money amounts that format as you type, ranges, ratings, filter chips, structured search queries, shortcut recorders and file inputs. Each is easy to build badly: suggestions from a server arrive out of order, pasting a code into split boxes fails, chips trap the keyboard, money is stored as floating point, and every Component reinvents its own suggestion list. The Chat Composer needs mentions, Identity deferred shortcode autocomplete here, and the Data Grid's filters want a structured query input.

## Solution

Twenty Components in `Gooey.Components`, built on three shared parts:

- A **suggestion engine**: the `ISuggestionSource` Strategy and one virtualized suggestion list, which cancel stale requests and drop late responses. Search Box, Autocomplete, Tag Box, Query Box, Phone Box and Tree Select use it.
- A **segmented input** Behavior for input split into fixed parts. Masked Box, Verification Code and Phone Box use it.
- One **Chip** Visual and Behavior. Tag Box tokens, Chip Group, Query Box tokens and Reaction Chips use it.

Every input works inside a forms-and-flows Field, so values flow through Forms and Validators apply.

| Group | Components |
| --- | --- |
| Text and suggestions | Search Box, Autocomplete (with trigger characters), Tag Box, Password Box, Inline Edit |
| Segmented and values | Masked Box, Verification Code, Phone Box, Money Box, Range Slider, Rating |
| Choice | Segmented Control, Chip Group, Tree Select, Transfer List |
| Power-user and files | Query Box, Shortcut Recorder, File Drop Zone, File Path Box, Knob |

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. Text and suggestions | components Wave 2 (Text Box), core M8 (Overlays), forms-and-flows Stage 1 | The suggestion engine, Search Box, Autocomplete with triggers, Chips, Tag Box, Password Box, Inline Edit, Automation, Scenario |
| 2. Segmented and values | Stage 1, unitsnet-extension 02 (generic value input Behaviors) | The segmented input Behavior, Masked Box, Verification Code, Phone Box and its metadata asset, Money Box, Range Slider, Rating |
| 3. Choice | Stage 1 | Segmented Control, Chip Group, Tree Select, Transfer List |
| 4. Power-user and files | Stages 1 and 3, commands-and-menus Stage 1 | Query Box, Shortcut Recorder, File Drop Zone, File Path Box, Knob |

Tickets are written for Stage 1 only.

## User Stories

### Suggestions and search

1. As a user, I want suggestions as I type, with my matches highlighted, so that I find things without typing them in full.
2. As an app developer, I want to supply suggestions from my own source, local or from a server, so that suggestions come from my data.
3. As a user on a slow connection, I want suggestions never to jump back to an older query's results, so that what I see always matches what I typed.
4. As a user, I want a Search Box with a clear button and my recent searches, so that I search quickly and repeat searches.
5. As a keyboard user, I want Up and Down to move through suggestions, Enter or Tab to accept and Esc to close, so that I never need the mouse.

### Mentions, shortcodes and chips

6. As a chat app user, I want typing `@` to suggest people, `#` to suggest channels and `:` to suggest emoji, so that I mention and react while typing.
7. As a user, I want a mention inserted as a token that is deleted as a whole, so that I do not leave half a name behind.
8. As a user, I want recipients and tags shown as removable chips, with Backspace removing the last one and arrows moving between them, so that I edit them easily.
9. As a user, I want pasting a comma-separated list into a Tag Box to create a chip for each item, so that I can paste addresses in one go.
10. As a user, I want invalid tags, such as a malformed email address, marked on the chip, so that I see which one is wrong.

### Text inputs

11. As a user, I want to reveal my password while typing and be warned when Caps Lock is on, so that I type it right the first time.
12. As an app developer, I want a strength meter whose rules I can replace, so that my password policy shows as the user types.
13. As a user, I want to rename items in place by clicking them or pressing F2, with Enter to save and Esc to cancel, so that renaming is quick.

### Segmented and value inputs

14. As a user, I want to type or paste a one-time code into split boxes, so that two-factor sign-in is fast.
15. As a user, I want masked inputs such as a postal code or an ID number to guide what I type and accept pasted values, so that I enter them correctly.
16. As a user, I want to pick my country and type a phone number that formats as I type, so that the number is valid and readable.
17. As a user, I want to enter money with my currency and my number format, so that amounts are clear.
18. As an app developer, I want money values as decimals, never floating point, so that amounts are exact.
19. As a user, I want a slider with two thumbs to set a minimum and a maximum, so that I filter by a range.
20. As a user, I want to rate with stars, by mouse, touch or keyboard, so that rating is quick.

### Choice

21. As a user, I want a Segmented Control to switch between a few options, such as list and grid view, so that the choice is compact and visible.
22. As a user, I want filter chips I can toggle, so that I narrow results with one click per filter.
23. As a user, I want to pick from a tree in a drop-down, with search, so that I can choose from deep hierarchies.
24. As an admin user, I want to move items between an available and a selected list, so that I manage memberships and permissions.

### Power-user and files

25. As a power user, I want a Query Box that understands `from:ana is:unread before:2026-11-01`, with suggestions for each key, so that I search precisely.
26. As an app developer, I want the Query Box to give me a structured filter, so that I can apply it to a Data Grid or my server.
27. As a user, I want to record a shortcut by pressing it, and be warned when it conflicts, so that I can change Key Bindings safely.
28. As a user, I want to drop files onto a zone or choose them with a Browse button, so that I attach files either way.
29. As a user, I want a path field with a Browse button for files and folders, so that I can type or pick a path.
30. As an audio or creative app user, I want a knob I can turn by dragging, scrolling or with the arrow keys, so that I adjust values the way audio tools do.

### Accessibility, Agents and contributors

31. As a screen reader user, I want suggestion lists, chips and segmented inputs announced with their roles, positions and values, so that they work without sight.
32. As an Agent author, I want my Agent to fill these inputs through Automation values, with the same validation as users, so that it cannot enter invalid data.
33. As a contributor, I want a fake suggestion source that is slow, failing and answers out of order, so that the race handling is tested.
34. As a contributor, I want a Scenario of typing into Autocomplete against a million-item remote source, so that suggestions cost nothing per keystroke.

## Implementation Decisions

### Suggestion engine

- `ISuggestionSource` is a public Strategy, synchronous or asynchronous. Requests are cancelled when the input changes, run after a debounce set by a Token, and a response that does not match the current query is dropped.
- One shared suggestion list in an Overlay: virtualized, with highlighted matches, groups and a loading row.
- Keys: Up and Down move, Enter or Tab accepts, Esc closes.

### Search Box

- A search icon, a clear button and suggestions from the engine.
- Recent searches are stored per user through the settings store.
- It reports a debounced query Signal. Esc clears, then blurs. Focus shortcuts such as Ctrl+F or `/` are Key Bindings the app defines.

### Autocomplete and triggers

- Autocomplete attaches to any Text Box.
- Trigger characters start a suggestion session at the caret: `@` for mentions, `#` for channels, `:` for emoji shortcodes from the identity-and-reactions data (`docs/specs/identity-and-reactions/spec.md`). Apps register their own triggers.
- An accepted item is inserted as an inline token Element that is selected and deleted as a whole. The Chat Composer gets mentions from this.

### Chips

- One Chip Visual and Behavior: removable, toggleable and focusable, with an optional icon or Avatar.
- In inputs, Backspace at the start of the text removes the last chip, and arrows move between chips.
- Tag Box tokens, Chip Group, Query Box tokens and Reaction Chips use it.

### Tag Box

- Chips plus a text input with suggestions.
- Pasting splits on commas and new lines into chips.
- Each tag is validated with the forms-and-flows Validators; an invalid chip is marked with an icon and text.

### Password Box

- A reveal toggle, a caps-lock warning read from the platform keyboard-state service when focused and as keys change, and an optional strength meter whose rules are a public Strategy.
- Paste is allowed; copy and cut are never allowed. The Wave 1 Text Box password mode stays the bare version.

### Inline Edit

- A label that becomes a Text Box on click or F2. Enter commits through a Command, Esc cancels, and Validators apply.

### Segmented input (Stage 2)

- A public Behavior for input split into fixed parts: the caret moves between parts, paste spreads across them, Backspace crosses part boundaries, and each part is validated.
- **Masked Box**: a mask such as `0000 AA` drives the parts.
- **Verification Code**: one box per character; platform one-time-code autofill where available.
- **Phone Box**: a country picker with flags and formatting as you type, with E.164 output. Phone metadata is compiled from libphonenumber's metadata into a lazily loaded asset.

### Value inputs (Stage 2)

- **Money Box**: amount and currency, culture-aware, stored as `decimal`, built on the generic value input Behaviors of the unitsnet-extension spec (`docs/specs/unitsnet-extension/spec.md`).
- **Range Slider**: two thumbs, marks and labels, keyboard per thumb.
- **Rating**: stars or a custom icon, half values optional, mouse, touch and keyboard.

### Choice (Stage 3)

- **Segmented Control**: a joined group of buttons for one or several choices.
- **Chip Group**: toggleable chips, single or multiple, wrapping onto new lines.
- **Tree Select**: a Select whose drop-down is a searchable Tree View.
- **Transfer List**: available and selected lists with move buttons, search and keyboard.

### Power-user and files (Stage 4)

- **Query Box**: a Search Box with structured tokens (`key:value`), suggestions per key from a schema the app supplies, and a structured filter object as output, usable by the Data Grid's filter Strategy (`docs/specs/data-views/spec.md`).
- **Shortcut Recorder**: captures a key chord, shows it with the Key Binding text of the commands-and-menus spec, and warns about conflicts.
- **File Drop Zone**: drop files, or choose them with Browse through the native file dialog; accepted types and size limits.
- **File Path Box**: a path field with a Browse button for files or folders through the native dialog.
- **Knob**: a rotary control adjusted by vertical drag, the mouse wheel or arrow keys.

### Forms, Automation and Agents

- Every input works inside a forms-and-flows Field (`docs/specs/forms-and-flows/spec.md`); incomplete masked, phone, money and verification values are invalid.
- Roles: `combobox`, `listbox`, `option`, `searchbox`, `slider`, `radiogroup` and others matching each Component (ADR-0008).
- Agents fill these inputs through Automation values, and the same Validators run.

### Package

- Everything lives in `Gooey.Components`. The phone metadata is a separate, lazily loaded asset.

### Glossary

- `CONTEXT.md` gains an Inputs section with Suggestion Source, Trigger, Chip, Tag Box, Segmented Input and Query Box.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: the value, the suggestions shown, chips, announcements, validation and allocations.
- **The headless window in `Gooey.Testing`** is the main seam, with the Animation Clock driving debounce.
- **A fake `ISuggestionSource`** is slow, failing and answers out of order.
- **A fake keyboard-state service** tests the caps-lock warning.
- **A fake settings store** tests recent searches.
- **Golden images** (WARP) of every Component's states, each Density, right-to-left, light, dark and high contrast.
- **Automation Tree assertions** for roles, positions and values.
- **Scenario** (ADR-0012): typing into Autocomplete against a simulated remote source of 1,000,000 items, at 0 bytes allocated per keystroke after warm-up and a p99 frame time under 8 ms.
- **No test-only hooks.**

## Out of Scope

- The Quantity Input: the unitsnet-extension spec.
- Date and time inputs: the Date and time spec (`docs/specs/date-and-time/spec.md`), whose pickers use the segmented input Behavior.
- Color inputs: the Color category spec.
- Signature and ink input: the Viewers and canvas category spec.
- Rich text with formatting: the Rich text editing category spec.

## Further Notes

- Stage 1 is ticketed under `issues/`; Stages 2 to 4 are ticketed when they become next.
- Reaction Chips (identity-and-reactions Stage 2) adopt the shared Chip from ticket 04.
- The settings store is `ISettingsStore` from the settings-and-preferences spec (`docs/specs/settings-and-preferences/spec.md`), with its scopes, policy locks and migration.
- The suggestion list's highlighted matches use Highlighted Text and `ITextMatcher` (`docs/specs/text-display-helpers/spec.md`).
- The Knob's vertical drag uses the `IPointerLock` seam of `docs/specs/creative-and-pro-tool-controls/spec.md`, so it continues past the screen edge.
