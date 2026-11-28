# 04: Jump to message

Status: ready-for-agent
Type: task
Blocked by: 03, and core-framework 06 (Command registry)

**What to build:** a user or Agent jumps to any message, loaded or not, such as a search result or the message a reply quotes, and sees it highlighted.

- [ ] `chat.jumpTo(messageId)` scrolls to a loaded message, or asks the Message Source for a window around it and replaces the loaded window.
- [ ] The target is anchored to the center of the view and highlighted for a time set by a Token.
- [ ] An unknown message ID is reported to the app and leaves the view unchanged.
- [ ] Tests jump to a loaded message, an unloaded message far back, and an unknown ID.
