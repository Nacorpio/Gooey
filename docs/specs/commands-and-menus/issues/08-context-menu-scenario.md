# 08: Context Menu Scenario

Status: ready-for-agent
Type: task
Blocked by: 05, and chat-list 06 (the default template)

**What to build:** a Scenario (ADR-0012) proves that a Context Menu opens instantly even in a long Chat List.

- [ ] Open a message's Context Menu in a Chat List of 100,000 messages, with items from the message, the Chat List and an Extension.
- [ ] The menu is visible in the first frame after the input.
- [ ] Nothing is allocated after warm-up, and frames stay at a p99 under 8 ms.
- [ ] The Scenario reports to the Scenario dashboard.
