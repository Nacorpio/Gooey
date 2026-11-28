# 02: Sticking to the bottom and Jump to latest

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** new messages keep the view at the bottom while the user is there, leave the view alone while they read history, and a "Jump to latest" button brings them back.

- [ ] At the bottom, the Scroll Anchor is the last message aligned to the bottom edge, and new or growing messages keep the view there with no special case.
- [ ] Away from the bottom, new messages do not move the view and increase an unread count.
- [ ] A "Jump to latest" button appears away from the bottom, shows the unread count, and runs `chat.scrollToLatest`.
- [ ] Tests append messages at the bottom and while reading history, and check the view and the count.
