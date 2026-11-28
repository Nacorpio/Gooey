# Chat List: the message list and the Chat Composer

Status: ready-for-agent

Grilled with the author on 2026-11-28 in two rounds; every recommendation was accepted. This spec builds on the core framework spec (virtualized list, Signal Collections, Commands, Automation), the components spec (Wave 1 to 3, Text Box), the markdown spec (message bodies) and the animated-images and media specs (attachments). The Chat List spike (`docs/specs/architecture-spikes/issues/01-chat-list-spike.md`) is a primary source: its data shape, struct-of-arrays layout and measurement loop are carried over, as the core spec allows.

## Problem Statement

Chat apps are Gooey's main target, and the Chat List is the Component they are judged by. The core framework offers a virtualized list, and the spike proved that 100,000 messages can scroll at 0 bytes per frame. But a chat is harder than a scrolling list: it sticks to the bottom as messages arrive, loads history above the view without moving it, jumps to a message far back, streams Agent responses token by token, groups messages by author and day, and has to work with the keyboard, screen readers and Agents. Without a Chat List every app builds these parts again, usually with jumps, flicker and allocations, and the Scenario that ADR-0012 budgets has no Component behind it.

## Solution

A `Gooey.Chat` package with two Components that apps put together themselves:

- **Chat List**, a virtualized list of messages. The app holds its message records in a Signal Collection and loads pages through a **Message Source**. A **Message Template** picks the Visual for each kind of message, and Elements are recycled as they scroll. Heights are estimated, then measured, and kept in a prefix sum; the view is held by a **Scroll Anchor** on a visible message, so prepending history, height changes and scale changes never move what the user sees. Sticking to the bottom is the same anchor on the last message.
- **Chat Composer**, a multi-line input built on the Text Box, which sends with a Command.

Every policy (templates, grouping, loading) is a replaceable Strategy, every action is a Command, and every measurement the spike made becomes a Scenario in CI.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. List | core M3 (layout, virtualized list), M4 (input), M7 (Automation), components Wave 1 | Virtualization with the Scroll Anchor, sticking to the bottom, the Message Source, jump to message, grouping, the Message Template and default template, streaming, keyboard, Automation, the memory probe, Scenarios |
| 2. Composer and selection | Stage 1, core Text editing, components Wave 2 (Text Box) | The Chat Composer, text selection across messages, copy |
| 3. Actions | Stage 2, components Wave 3 (Menu, Context Menu, Tooltip), commands-and-menus Stage 1 | The message toolbar, the context menu, reactions |

Tickets are written for Stage 1 only.

## User Stories

### Scrolling and history

1. As a chat app user, I want the conversation to open at the newest message, so that I see what is new first.
2. As a chat app user, I want new messages to keep the view at the bottom while I am there, so that I can follow the conversation without scrolling.
3. As a chat app user, I want the view to stay still while I read history, even as new messages arrive, so that nothing pulls me away from what I am reading.
4. As a chat app user, I want a "Jump to latest" button with the number of unread messages, so that I can get back to the bottom in one click.
5. As a chat app user, I want older messages to load as I scroll up, without the view jumping, so that I can read the whole history smoothly.
6. As a chat app user, I want to jump to a message far back, such as a search result or the message a reply quotes, and see it highlighted, so that I can find context quickly.
7. As a chat app user, I want messages that change height (an image loading, an edit, a different UI Scale) to leave the message I am reading where it is, so that the view never shifts under me.
8. As an app developer, I want to load pages of messages through a Message Source I control, so that my app keeps control of networking, caching and gaps in history.
9. As an app developer, I want loading and error rows while a page loads or fails, with retry, so that a slow connection is visible but harmless.

### Structure and look

10. As a chat app user, I want consecutive messages from the same author grouped, with the avatar and name shown once, so that the conversation is easy to scan.
11. As a chat app user, I want day separators and a "New messages" line at the first unread message, so that I know where I left off.
12. As an app developer, I want to replace the grouping rules, so that my app can group by thread or by time window.
13. As an app developer, I want to choose a Visual per kind of message, such as system notices or cards, so that each kind looks right.
14. As an app developer, I want a dense, polished default message template with avatar, name, time, a Markdown body, attachments, a reply preview, reactions and a delivery state, so that I get a good chat without designing one.
15. As a chat app user, I want the list to follow my Density and UI Scale, so that I can see more or fewer messages at once.

### Streaming

16. As a chat app user, I want an Agent's response to appear token by token, so that I can start reading before it finishes.
17. As a chat app user, I want the view to follow a streaming response only while I am at the bottom, so that I can scroll up and read while it streams.
18. As an app developer, I want a streaming token to update one text Element without laying out the list again, so that streaming stays cheap in a long chat.

### Composer, selection and actions

19. As a chat app user, I want Enter to send and Shift+Enter to add a new line, so that I type the way I do in other chat apps.
20. As a chat app user, I want the composer to grow with my text up to a limit and then scroll, so that long messages stay editable.
21. As a chat app user, I want to paste or drop files to attach them, so that I can share files quickly.
22. As a chat app user, I want reply and edit modes shown above the input, cancelled with Esc, and Up in an empty composer to edit my last message, so that I can correct and reply quickly.
23. As a chat app user, I want to select text across several messages and copy it as plain text or Markdown, so that I can quote a conversation.
24. As a chat app user, I want a toolbar on hover or focus and a context menu with reply, react, copy, edit and delete, so that message actions are close at hand.
25. As an app developer, I want to add my own message actions as Commands, so that my app can offer, for example, "Create task".

### Keyboard, accessibility and Agents

26. As a keyboard user, I want arrow keys to move between messages, Home and End to go to the oldest loaded and the newest, and Tab to move into a message's links and buttons, so that I can use the chat without a mouse.
27. As a screen reader user, I want each message read with its author, time and text, and new messages from others announced politely, so that I can follow the conversation.
28. As a screen reader user, I want a streaming response announced once when it finishes, not token by token, so that the screen reader stays usable.
29. As an Agent author, I want Commands to scroll to the latest message, jump to a message, load older messages, send and act on messages, so that my Agent uses the chat the way a user does.
30. As an Agent author, I want each message to keep a stable Automation ID from the app's message ID, so that my Agent can find it again after it scrolls away and comes back.

### Contributors and performance

31. As a contributor, I want a fake Message Source that simulates slow pages, gaps, errors and jump targets, so that loading is tested without a server.
32. As a contributor, I want a check that the anchored message stays at the same pixel after every prepend, height change and scale change, so that jumps are caught in CI.
33. As a contributor, I want Scenarios for 100,000 messages at normal and dense layouts, streaming with GIFs, prepending history, a far jump and 1,000,000 messages in memory, so that every claim is measured.

## Implementation Decisions

### Package

- `Gooey.Chat` holds the Chat List, the Chat Composer and their Strategies. It depends on `Gooey.Components` and `Gooey.Markdown`. Media plugs in through the attachment Slot, so there is no dependency on `Gooey.Media`. ADR-0021 gets a note.

### Data

- The app holds its own message records in a Signal Collection (ADR-0017). Each record supplies a stable message ID and a kind; the Chat List never copies the app's data into its own model.
- A **Message Source** (`IMessageSource`, a public Strategy) loads pages of older and newer messages and a window of messages around a target ID. Gaps in history are allowed; the list shows a loading row at each open end.
- A **Message Template** Strategy maps a message kind to a Visual. Elements of the same kind are recycled as messages scroll in and out (ADR-0003); a recycled Element keeps no state from its previous message.

### Heights and the Scroll Anchor

- Each message has an estimated height until it is measured. Measured heights are kept in a Fenwick tree, so the offset of any message and the message at any offset are found in O(log n), and one height change costs O(log n).
- The view is held by a **Scroll Anchor**: a visible message and its offset from the top of the viewport. After a prepend, a height change, a Density or UI Scale change, or a resize, the scroll offset is recomputed so the anchored message stays at the same pixel.
- Being at the bottom means the anchor is the last message, aligned to the bottom edge. New messages and growing streaming messages then keep the view at the bottom with no special case. When the anchor is not the last message, new messages do not move the view and increase the unread count on "Jump to latest".
- Density and UI Scale changes re-measure only the visible messages; others are measured again when they scroll into view.

### Jump to message

- `chat.jumpTo(messageId)` asks the Message Source for a window around the target when it is not loaded, replaces the loaded window, anchors the target to the center of the view and highlights it for a time set by a Token.

### Grouping

- A grouping Strategy decides author groups (same author within 5 minutes by default, a Token), day separators and the "New messages" line at the first unread message. Separators and the line are rows in the virtualized list, not decorations on messages.

### Default template

- Avatar, name and time on the first message of a group; a Markdown body (`docs/specs/markdown/spec.md`); an attachment Slot for images, Animated Images and Videos; a reply preview; a reactions row; a delivery or edited state. The time is a Relative Time (`docs/specs/date-and-time/spec.md`). Tool calls in a message render as Tool Call Cards (`docs/specs/agents/spec.md`). Dense by default, following Density and the built-in Gooey Theme. Every part is a Token or a Slot.

### Streaming

- A streaming message is bound to a Signal; each token updates one text Element (the Markdown View's streaming, markdown 06). The list does not lay out again; only the prefix sum entry of that message changes when its height does.
- While streaming, the Automation Tree marks the message busy and announces "responding"; when it finishes, its content is announced once.

### Chat Composer

- Built on the multi-line Text Box. Enter runs `chat.send`, Shift+Enter inserts a new line; both are Key Bindings as data.
- It grows up to a maximum number of lines (a Token) and then scrolls. It has an attachment Slot and accepts pasted and dropped files.
- Reply and edit modes show a banner above the input; Esc cancels them. Up in an empty composer edits the user's last message.
- Plain text only; rich-text editing is out of scope.

### Selection and copy

- Text selection spans messages with drag and Shift+click. The selection is stored as message IDs and text offsets, so it survives recycling and scrolling.
- Copy produces plain text and Markdown; a selection over several messages adds author and time headers.

### Actions

- A toolbar on hover or focus and a context menu offer the same actions, each a Command: `chat.reply`, `chat.react`, `chat.copy`, `chat.edit`, `chat.delete`. Apps add their own.
- Reactions are a row of Reaction Chips, and the reaction picker is a Slot filled by the Emoji Picker by default (`docs/specs/identity-and-reactions/spec.md`).

### Keyboard and focus

- Arrow keys move focus between messages; the focused message shows its toolbar. Home and End go to the oldest loaded and the newest message. Tab moves into the focused message's links and buttons.
- Focus is held by message ID, so it survives recycling.

### Automation and Agents

- The Chat List has role `log`; each message has role `article`, named by author, time and the start of its text, with a stable Automation ID from the message ID (ADR-0008).
- New messages from others are announced politely; the user's own sent messages are not.
- The Automation Snapshot covers the loaded window and reports the total count, not every message.
- Commands (ADR-0010): `chat.scrollToLatest`, `chat.jumpTo`, `chat.loadOlder`, `chat.send` and the message actions.

### Glossary

- `CONTEXT.md` gains Chat List, Chat Composer, Message Source, Message Template and Scroll Anchor.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: which messages are drawn and where, the scroll offset, focus, announcements, Commands and allocations. It never reaches into the prefix sum or the recycling pool.
- **The headless window in `Gooey.Testing` is the main seam**, with the recording backend asserting which messages are drawn at which positions.
- **A fake `IMessageSource`**, supplied through its public Strategy, simulates slow pages, gaps, errors and jump targets.
- **A synthetic message generator** with a fixed seed produces 1 to 10 lines, authors, days and attachments, following the spike's data shape.
- **The anchor check**: the anchored message's position on screen before and after each prepend, height change, Density or UI Scale change and resize must be equal to the pixel.
- **Golden images** (WARP) of the default template at each Density, in light and dark, and right-to-left.
- **Automation Tree assertions** for roles, names, announcements and stable IDs.
- **Scenarios** (ADR-0012), each within the Chat List budget of a p99 frame time under 8 ms and 0 bytes allocated per frame:
  - 100,000 messages at normal Density, and in the spike's dense four-column layout;
  - an Agent response streaming while 30 GIFs play (with animated-images 09);
  - prepending 50 pages of history while scrolling, with zero anchor movement;
  - a jump to an unloaded message 50,000 messages back, under 100 ms to the first frame;
  - 1,000,000 messages loaded, within the memory budget the probe ticket records.
- **No test-only hooks.**
- **Prior art**: the spike's `FrameRecorder` and data generator, the markdown spec's Chat List Scenario (markdown 15), and animated-images 09.

## Out of Scope

- A full chat-app shell (sidebar, channel list, headers): apps assemble it.
- Rich-text editing in the composer, mentions autocomplete and slash commands in the composer: the rich Chat Composer mode of `docs/specs/rich-text-editing/spec.md` (Stage 2).
- Threads as a separate view.
- The Emoji Picker, Reaction Chips and Avatars: the identity-and-reactions spec.
- Networking, end-to-end encryption and message storage: the app's, behind the Message Source.
- Voice and video calls.

## Further Notes

- Stage 1 is ticketed under `issues/`; Stages 2 and 3 are ticketed when they become next.
- The memory probe records the per-message cost and the 1,000,000-message budget in this spec.
- System One's smart Chat Lists (classification and urgency) feed the grouping and sorting Strategies later; they need nothing more from this spec.
- Voice messages reach the Chat List through the attachment Slot from the `Gooey.Chat.Media` bridge package of `docs/specs/media-and-audio/spec.md`, so `Gooey.Chat` still does not depend on `Gooey.Media`.
