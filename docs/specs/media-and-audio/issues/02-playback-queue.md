# 02: Playback Queue

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** the next item plays on its own when a session ends.

- [ ] `IPlaybackQueue` is a public Strategy that supplies the next Media Source when a session ends.
- [ ] With no queue, playback stops at the end.
- [ ] Tests use a fake queue and the fake `IAudioOutput` to play three items in a row.
