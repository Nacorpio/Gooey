# 09: Automation and Commands

Status: ready-for-agent
Type: task
Blocked by: 06, and core-framework M7 (Automation), not yet ticketed

**What to build:** screen readers and Agents see the conversation as a log of messages, are told about new ones, and control the list with Commands (ADR-0008, ADR-0010).

- [ ] The Chat List has role `log`; each message has role `article`, named by author, time and the start of its text.
- [ ] Each message has a stable Automation ID from the app's message ID, which survives recycling.
- [ ] New messages from others are announced politely; the user's own sent messages are not.
- [ ] The Automation Snapshot covers the loaded window and reports the total count.
- [ ] `chat.scrollToLatest`, `chat.jumpTo` and `chat.loadOlder` are Commands with a safe Command Risk.
- [ ] Tests assert on the Automation Tree, the announcements and each Command.
