# 04: Visibility and the decoder budget

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** clips that play only when visible and share a limited number of decoders, so a chat full of clips stays fast.

- [ ] A Video that is scrolled out of view or virtualized pauses and stops decoding.
- [ ] The number of concurrent decoders is a Token, default 4; Videos beyond it show their Poster Frame.
- [ ] When the budget is full, the Videos nearest the center of the viewport get decoders first, and decoders move as the user scrolls.
- [ ] The playback policy is a public, replaceable Strategy; a test replaces it with play-on-hover.
- [ ] A Scenario scrolls a Chat List of 100,000 messages with a clip every tenth message and the budget full, within the Chat List budget at 0 bytes per frame.
