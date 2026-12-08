# 08: Keyboard and focus

Status: ready-for-agent
Type: task
Blocked by: 06, and core-framework 50 and 51 (keyboard and focus)

**What to build:** a keyboard user moves through the conversation message by message and into each message's links and buttons.

- [ ] Arrow keys move focus between messages; Home and End go to the oldest loaded and the newest message.
- [ ] Tab moves into the focused message's links and buttons, and Shift+Tab back out.
- [ ] Focus is held by message ID, so it survives recycling, scrolling and history loading.
- [ ] The focused message is scrolled into view, and the focus ring follows the Theme.
- [ ] Tests drive every key in a headless window, including focus on a message that scrolls away and back.
