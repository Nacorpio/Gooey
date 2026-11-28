# 01: Playback Session

Status: ready-for-agent
Type: task
Blocked by: media Stage 3a (Audio Player), not yet ticketed

**What to build:** playback that keeps going when the Element that started it is recycled.

- [ ] A Playback Session is owned by the window's Environment and keyed by Media Source.
- [ ] Elements attach to and detach from a session; detaching never stops playback, and reattaching shows the current state.
- [ ] Sessions follow the media spec's audio focus policy.
- [ ] Tests use the fake `IAudioOutput` and a fake Media Source to recycle a playing Element and check that playback continues.
