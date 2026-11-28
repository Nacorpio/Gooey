# Identity and reactions: Avatars, Presence, the Emoji Picker and Reaction Chips

Status: ready-for-agent

Grilled with the author on 2026-11-28 in one round; every recommendation was accepted, and the author then asked for Presence to be customizable, so statuses come from an open registry. This is the first of the Component category specs listed in the components spec's Further Notes. It builds on the components spec (Wave 1 and Wave 3), the core framework spec (Images, color emoji, Signals, Commands, Automation), the animated-images spec (animated avatars) and the density spec, and it fills the emoji picker gap that the Chat List spec leaves open.

## Problem Statement

Chat apps show people everywhere: an avatar on every author group, who is online, a card with details on hover, and reactions under messages. Gooey has none of these. Every app would draw its own avatar circles, compute its own initials (and get them wrong for names that start with an emoji or a combining mark), mark presence with colored dots that color-blind users cannot tell apart, and either ship its own emoji picker or leave reactions out. The Chat List's default template has an avatar spot and a reactions row with nothing built in to fill them.

## Solution

Six Components in `Gooey.Components`, used in chat and anywhere else people appear (comments, documents, lists):

- **Avatar**: a person's picture, falling back to initials and then to an icon, sized and shaped by Tokens.
- **Avatar Group**: several Avatars stacked, with a "+k" chip for the rest.
- **Presence**: a status shown on an Avatar with both a color and a shape.
- **Persona Card**: a hover card with the person's details and actions.
- **Emoji Picker**: a searchable, keyboard-friendly picker over Unicode emoji and the app's custom emoji.
- **Reaction Chips**: an emoji with a count under a message, toggled with a Command.

Emoji data is compiled at build time into a compact asset that loads on first use, so it never costs startup time.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. People | components Wave 1, core M3 (Images) | Avatar, Avatar Group, Presence |
| 2. Emoji and reactions | Stage 1, components Wave 3 (Popover, Tooltip) | The emoji data asset, the Emoji Picker, Reaction Chips, custom emoji |
| 3. Persona Card | Stage 1, components Wave 3 (Popover) | The Persona Card |

Tickets are written for Stage 1 only.

## User Stories

### Avatars and presence

1. As a chat app user, I want to see each author's picture next to their messages, so that I recognize people at a glance.
2. As a chat app user, I want people without a picture shown with their initials on a stable color, so that I can still tell them apart.
3. As a user whose name starts with an emoji, an accented letter or a non-Latin script, I want my initials shown correctly, so that my Avatar is not broken.
4. As an app developer, I want Avatar sizes and shapes as Tokens, so that my Theme decides between circles and rounded squares.
5. As a chat app user, I want an Avatar to show initials while its picture loads and an icon when it fails, so that there is never an empty hole.
6. As a chat app user, I want animated avatars to play only when I hover them, and never with reduced motion, so that a long chat is not distracting.
7. As a chat app user, I want a group of participants shown as overlapping Avatars with a "+k" chip, so that I see who is in a conversation without a long list.
8. As a chat app user, I want to see whether someone is online, away, busy, in do not disturb or offline, so that I know whether to expect an answer.
9. As a color-blind user, I want each presence status to have its own shape as well as color, so that I can tell them apart.
10. As a screen reader user, I want an Avatar's name and presence read together, so that I hear who it is and whether they are available.
11. As an app developer, I want presence bound to a Signal, so that a status change redraws only that Avatar.
12. As an app developer, I want to register my own presence statuses and restyle the built-in ones, with their colors, shapes, position and size, so that presence matches my service and Theme.

### Persona Card

13. As a chat app user, I want a card with a person's name, picture, presence and custom status when I hover or press Enter on their Avatar, so that I learn more without leaving the chat.
14. As an app developer, I want to add actions such as "Message" or "Call" to the Persona Card as Commands, so that it leads somewhere useful.

### Emoji and reactions

15. As a chat app user, I want an Emoji Picker with search, categories, recent emoji and a preview of each name, so that I find the emoji I want quickly.
16. As a user who does not speak English, I want to search emoji in my language, so that the picker works for me.
17. As a chat app user, I want my skin tone and recent emoji remembered, so that I do not choose them again.
18. As a keyboard user, I want to use the whole Emoji Picker from the keyboard, so that I do not need a mouse.
19. As an app developer, I want to add my service's custom emoji to the picker, so that users find them next to Unicode emoji.
20. As an app developer, I want to change the emoji font through a Token, so that my app can use Twemoji or Noto instead of the system font.
21. As a chat app user, I want reactions under a message shown as chips with counts, highlighted when I reacted, so that I see how people responded.
22. As a chat app user, I want to click a reaction to add or remove mine, and hover it to see who reacted, so that reacting takes one click.
23. As an Agent author, I want reacting and picking an emoji to be Commands, so that my Agent can react the way a user does.

### Contributors and performance

24. As a contributor, I want a fake image source that simulates slow, failed and animated pictures, so that every Avatar state is tested.
25. As a contributor, I want golden images of every size, shape, fallback and status, so that Avatars stay polished.
26. As a contributor, I want a Scenario of a Chat List with an Avatar and presence on every author group, so that people in a dense chat cost nothing per frame.
27. As an app developer, I want the emoji data to load only when first needed, so that it never slows startup.

## Implementation Decisions

### Package and assets

- All six Components live in `Gooey.Components`; no new package. Avatars, presence and reactions are useful outside chat.
- The emoji data is a separate asset, loaded the first time the Emoji Picker or Reaction Chips need it, never at startup.

### Avatar

- Content in order: the image from the app's Image Source, then initials, then an icon.
- Initials are up to two user-perceived characters (grapheme clusters), taken from the first and last words of the name; names that start with an emoji use the emoji; names in scripts without case or word breaks use the first grapheme.
- The fallback color is chosen from a Token palette by a stable hash of the person's ID, not the name, so it survives renames; the initials color is checked against it for contrast.
- Shape is a Token (circle or rounded square). Sizes come from a Token ramp from 16 to 96 device-independent pixels, and follow Density and UI Scale.
- Initials show until the image is decoded; a failed image shows the icon.
- Animated avatars play through Animated Image (`docs/specs/animated-images/spec.md`), on hover only by default, and stay on their first frame with reduced motion.

### Avatar Group

- Overlapping Avatars with at most N shown (a Token), a ring around each Avatar (a Token) to separate them, and a "+k" chip for the rest.
- The chip opens a list of the remaining people in a Popover once components Wave 3 exists; before that, it exposes the list through Automation only.

### Presence

- Statuses come from an open registry, like Densities. Online, away, busy, do not disturb and offline are built in; apps, Extensions and Themes register their own, such as "in a meeting" or "focusing".
- A status declares a name (public contract, ADR-0023), a color Token, a shape (an icon glyph or a Path), its Automation text, and whether it counts as available. Registering a status without a shape, or with the same color and shape as another, is reported, so color is never the only signal.
- Themes restyle any status, built in or registered, through Tokens and the Presence Part's Styles; an app can replace the Presence Visual entirely.
- Presence is a Part of the Avatar, placed at its bottom-end corner by default, which adjusts to the Avatar's shape. Its corner, size and ring are Tokens.
- The status is bound to a Signal, so a change redraws only that Avatar, and the status text joins the Avatar's Automation name.

### Persona Card

- A hover card in a Popover, opened after a delay set by a Token or by Enter on a focused Avatar, closed with Esc or by moving away.
- It shows the Avatar, name, Presence and custom status, and an actions Slot whose actions are Commands.

### Emoji data

- Unicode's `emoji-test.txt` (groups and skin tones) and CLDR annotations (names and search keywords in many languages) are compiled at build time into one binary asset, pinned to one Emoji version.
- Emoji draw through the core color emoji path, with Segoe UI Emoji on Windows by default. The emoji font is a Token.
- Custom emoji, such as a chat service's own images, come from a public Custom Emoji Source Strategy and appear in search and categories next to Unicode emoji.
- The data also carries shortcodes for the `:` trigger of the Autocomplete in the Advanced inputs spec (`docs/specs/advanced-inputs/spec.md`).

### Emoji Picker

- A Popover with a search box, category tabs, a virtualized grid and a preview footer with the emoji's name.
- Recent and frequently used emoji and the chosen skin tone are stored per user through the settings store that Density and UI Scale use.
- Every part works from the keyboard: arrow keys in the grid, Tab between search, tabs and grid, Enter to pick, Esc to close.
- The `emoji.pick` Command opens it, and the API returns `ValueTask<Emoji?>`.

### Reaction Chips

- A chip shows an emoji and a count, highlighted when the user reacted. Clicking it toggles the user's reaction through `chat.react`.
- Hovering shows a Tooltip with the first N people who reacted (a Token). An add button opens the Emoji Picker.
- Count changes animate with a Motion Token, and not with reduced motion. Chips wrap onto new lines.
- The Chat List's reaction picker Slot (`docs/specs/chat-list/spec.md`) uses the Emoji Picker by default.

### Deferred

- `:shortcode:` autocomplete while typing belongs to the Advanced inputs spec (its trigger autocomplete); this spec only supplies the shortcode data.
- Reaction Chips use the shared Chip of the Advanced inputs spec.

### Glossary

- `CONTEXT.md` gains an Identity section with Avatar, Avatar Group, Presence, Persona Card, Emoji Picker, Reaction Chip and Custom Emoji.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: drawn pixels, the content an Avatar falls back to, Automation names, Commands and allocations.
- **The headless window in `Gooey.Testing`** with the recording backend is the main seam.
- **A fake image source**, supplied through the public Image Strategy, simulates slow, failed and animated pictures.
- **Golden images** (WARP) for every size and shape, each fallback, each Presence status, a group with overflow, light, dark and high contrast, and right-to-left.
- **Unit tests for initials** cover emoji at the start, combining marks, CJK, Arabic and Hebrew names, single-word names and empty names.
- **A hash stability test** checks that one ID gets the same color across runs and machines.
- **Automation Tree assertions** for names that include presence, and for the "+k" chip.
- **Scenario** (ADR-0012): a Chat List of 100,000 messages with an Avatar and Presence on every author group, at 0 bytes allocated per frame and within the Chat List budget.
- **Stage 2** adds a startup check that the emoji asset is not loaded before first use, and a load-time budget for the first open of the Emoji Picker.
- **No test-only hooks.**

## Out of Scope

- `:shortcode:` autocomplete: the Advanced inputs spec.
- Uploading or cropping avatar pictures.
- Presence sources (networking, idle detection): the app's, bound through a Signal.
- Stickers and GIF search: a later spec, building on Animated Image.
- Animated reactions beyond the count animation, such as bursts.

## Further Notes

- Stage 1 is ticketed under `issues/`; Stages 2 and 3 are ticketed when they become next.
- Chat List ticket 06 (the default template) uses the Avatar from ticket 01 of this spec.
- The settings store is `ISettingsStore` from the settings-and-preferences spec (`docs/specs/settings-and-preferences/spec.md`), with its scopes, policy locks and migration.
- The Status registry of `docs/specs/monitoring-and-live-status/spec.md` is built on the same registry mechanism as Presence; the two stay separate registries.
- Comment Threads and the Collaborator Bar of `docs/specs/collaboration/spec.md` use Personas, the Avatar Group and Reaction Chips.
