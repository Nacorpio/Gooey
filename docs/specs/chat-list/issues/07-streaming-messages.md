# 07: Streaming messages

Status: ready-for-agent
Type: task
Blocked by: 02, 06, and markdown 06 (streaming into the Markdown View)

**What to build:** an Agent response streams into a message token by token, cheaply, and the view follows it only while the user is at the bottom.

- [ ] A streaming message is bound to a Signal; each token updates one text Element, and the list does not lay out again.
- [ ] When its height changes, only that message's entry in the prefix sum changes.
- [ ] At the bottom, the view follows the growing message; away from the bottom, it does not move.
- [ ] While streaming, the Automation Tree marks the message busy and announces "responding"; when finished, its content is announced once.
- [ ] Streaming into a list of 100,000 messages allocates 0 bytes per frame.
- [ ] Tests stream tokens at the bottom and while reading history, and check the announcements.
