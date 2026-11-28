# 06: HTTP Media Source, buffering, limits and errors

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** a built-in HTTP Media Source, a visible buffering state, and limits that refuse hostile media with an error the app can show.

- [ ] An HTTP Media Source reads with range requests, so seeking does not download the whole file.
- [ ] A Video whose source is slow shows a buffering state and never blocks the UI thread.
- [ ] Limits on resolution, duration and bitrate are checked before playback; media beyond them is refused with an error reported to the app.
- [ ] A fake `IMediaByteSource` simulates slow, stalled, truncated and hostile input, and tests cover each case.
- [ ] The file and HTTP sources are fuzzed in CI.
