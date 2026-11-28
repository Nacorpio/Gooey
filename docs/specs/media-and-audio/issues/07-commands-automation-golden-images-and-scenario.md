# 07: Commands, Automation, golden images and the Scenario

Status: ready-for-agent
Type: task
Blocked by: 03, 04, 05, 06

**What to build:** voice messages are usable by Agents and screen readers, verified visually, and cheap in dense chats.

- [ ] `voice.play`, `voice.pause`, `voice.setSpeed` and `voice.showTranscript` are Commands with generated schemas.
- [ ] Automation exposes playback state, position, duration, played state and transcript; audio data never crosses Automation or enters the Flight Recorder.
- [ ] Golden images (WARP) of the Voice Message states and the Mini Player at each Density, light, dark, high contrast and right-to-left.
- [ ] Scenario: scrolling a Chat List of 1,000 voice messages while one plays and recycles into the Mini Player, at a p99 frame time under 8 ms and 0 bytes allocated per frame after warm-up.
