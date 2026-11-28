# 06: `Gooey.Chat.Media` bridge

Status: ready-for-agent
Type: task
Blocked by: 02, 03, chat-list Stage 1

**What to build:** voice messages in the Chat List, without `Gooey.Chat` depending on `Gooey.Media`.

- [ ] A `Gooey.Chat.Media` package that depends on `Gooey.Chat` and `Gooey.Media`.
- [ ] A Chat List template that puts a Voice Message in the attachment Slot.
- [ ] An `IPlaybackQueue` that supplies the next unplayed voice message in the Chat List.
- [ ] The Mini Player's "jump to source" Command scrolls the Chat List to the message.
