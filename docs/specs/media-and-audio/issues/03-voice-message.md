# 03: Voice Message

Status: ready-for-agent
Type: task
Blocked by: 01, settings-and-preferences Stage 1

**What to build:** a voice message bubble that shows whether it was heard and remembers the listener's speed.

- [ ] A chat-bubble preset over the Audio Player, attached to a Playback Session.
- [ ] The played state is an app-owned Signal; the bubble marks it played when playback starts and shows a dot while unplayed.
- [ ] The waveform uses app peaks or computed peaks; a progress ring shows while the source buffers.
- [ ] The chosen speed is stored per user through `ISettingsStore`.
- [ ] Tests use a fake settings store and scripted Input Events.
