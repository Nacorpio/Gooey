# Media: video and audio playback

Status: ready-for-agent

Grilled with the author on 2026-11-28 in two rounds, with one research pass on Media Foundation and Direct3D 12; every recommendation was accepted. This spec takes over decisions 2, 4 and 6 of the animated-images spec (`docs/specs/animated-images/spec.md`), which moved video and audio into `Gooey.Media`, and builds on the core framework and components specs.

## Problem Statement

Chat apps, Gooey's main target, are full of media: short looping clips that chat services send in place of GIFs, longer videos with sound, and voice messages. Gooey can play animated images but nothing else. An app developer has no way to show a video, play a voice message, or put a player with captions on screen, and no way to do it without giving up what Gooey promises: idle windows that draw nothing, zero allocations per frame, dense screens, and testable timing.

## Solution

Two packages: `Gooey.Media`, with the platform-neutral API and the Video, Video Player and Audio Player Components, and `Gooey.Media.Windows`, which decodes through Media Foundation with hardware acceleration and hands frames to the Direct3D 12 renderer without copying them. Apps supply bytes through a Media Source they control. A playing clip costs one textured quad per video frame and wakes the window only when its next frame is due. Policies for scarce resources (hardware decoders, the user's attention to sound) are replaceable Strategies, and every external dependency (bytes, decoder, audio device) is a Strategy, so the whole pipeline is testable on a CI runner without a GPU.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| Probe | nothing | Which Media Foundation decoders the CI runners have |
| 1. Clips | core M3 (texture upload) and M2 (Animation Clock) | Video with Media Sources, sharing decoded frames from Direct3D 11 to 12, the decoder budget, visibility rules, Poster Frames, input limits |
| 2. Audio | Stage 1 | WASAPI output, the audio clock as master, volume, sound on Video, audio focus |
| 3a. Audio Player | Stage 2, components Wave 2 (Slider) | Voice messages with waveform, seek and speed |
| 3b. Video Player | Stage 2, components Wave 3 (Tooltip, Menu) | Playback controls, WebVTT captions, fullscreen |

Tickets are written for the next stage only, as in the core and components specs.

## User Stories

### Clips

1. As an app developer, I want a Video Component that plays a clip from a Media Source, so that I can show the short videos chat services send in place of GIFs.
2. As a chat app user, I want inline clips to start playing muted and loop, so that the chat feels alive without making noise.
3. As an app developer, I want a playing clip to cost one textured quad per frame with no CPU copy, so that clips in a dense chat stay cheap.
4. As an app developer, I want a playing clip to wake the window only when its next frame is due, so that a 30 fps clip draws 30 frames per second, not the display's refresh rate.
5. As an app developer, I want clips that scroll out of view to pause and stop decoding, so that a long chat uses no decode time on what nobody sees.
6. As an app developer, I want a Poster Frame shown while a clip is not playing, so that every clip has a picture even before it plays.
7. As an app developer, I want a budget for concurrent hardware decoders, set by a Token, so that twenty clips on screen do not exceed what the hardware can decode.
8. As a chat app user, I want the clips nearest the center of the view to play first when the budget is full, so that the clip I am looking at plays.
9. As an app developer, I want to replace the playback policy, so that my app can, for example, play clips only on hover.
10. As an app developer, I want the same muted looping clip repeated across many messages to be decoded once, so that a popular reaction clip costs one decoder.
11. As an app developer, I want HDR and 10-bit video to look right on an SDR display, so that phone videos do not look washed out.

### Sources

12. As an app developer, I want to supply media bytes through a Media Source with random access, so that my app keeps control of networking, authentication and caching.
13. As an app developer, I want built-in file and HTTP Media Sources, so that common cases need no code.
14. As an app developer, I want a slow Media Source to show buffering instead of freezing the UI, so that the app stays responsive on a bad connection.
15. As an app developer, I want media that is too large, too long or malformed to be refused with an error I can show, so that a hostile file cannot hang or crash the app.

### Audio

16. As an app user, I want videos to play with sound in sync with the picture, so that speech matches lips.
17. As an app user, I want to change the volume and mute, so that I control how loud the app is.
18. As an app user, I want starting one video or voice message with sound to pause the other sound playing in the window, so that two voices never talk over each other.
19. As an app developer, I want to replace the audio focus policy, so that my app can mix sounds if it needs to.
20. As an app developer, I want to route audio through my own audio output, so that I can send sound to a specific device or a virtual one.

### Audio Player

21. As a chat app user, I want to play a voice message with a waveform and a seek bar, so that I can see its length and jump to any point.
22. As a chat app user, I want to play voice messages at 1.5× or 2× speed, so that I listen faster.
23. As an app developer, I want to supply the waveform peaks my chat service sends, so that the waveform appears without decoding the audio.
24. As an app developer, I want Gooey to compute peaks off the UI thread and cache them when I have none, so that the waveform appears without blocking the UI.

### Video Player

25. As an app user, I want a Video Player with play and pause, a seek bar, volume, speed and fullscreen, so that I can watch longer videos comfortably.
26. As a deaf or hard-of-hearing user, I want WebVTT captions styled by the Theme and readable over any video, so that I can follow speech.
27. As an app user, I want fullscreen to fill the screen with the player alone, so that I watch without distractions.
28. As a game or presentation app developer, I want a public fullscreen API for windows, so that I can make any window fullscreen, not only a player.

### Accessibility, Agents and control

29. As a keyboard user, I want every player control to work from the keyboard, so that I can watch without a mouse.
30. As an Agent author, I want play, pause, seek, volume, mute, speed, captions and fullscreen as Commands, so that my Agent controls media the way a user does.
31. As a screen reader user, I want Videos and players announced with their role, name, playback state and position, so that I know what is playing.
32. As an app user with reduced motion turned on, I want clips to stay on their Poster Frame until I play them, so that the app respects my setting.

### Contributors and tests

33. As a contributor, I want tests to run with a synthetic decoder that produces numbered frames, so that timing, sync, budget and visibility can be checked exactly without a hardware decoder.
34. As a contributor, I want a fake audio output that drives the audio clock, so that sync tests run without a sound card.
35. As a contributor, I want a fake Media Source that simulates slow, truncated and hostile input, so that error handling is tested.
36. As a contributor, I want a Media Foundation integration test that runs wherever an H.264 decoder exists, so that the real pipeline is covered too.
37. As a contributor, I want Scenarios with dense screens of clips, so that the performance claims are checked in CI.

## Implementation Decisions

### Packages

- `Gooey.Media` holds the platform-neutral API, the Strategies and the Components; it depends on `Gooey`, and on `Gooey.Components` for the players.
- `Gooey.Media.Windows` holds the Media Foundation and WASAPI code. macOS (AVFoundation) and Linux get their own packages later. ADR-0021 gets a note.

### Decoding and the GPU path

- Decoding uses the Media Foundation Source Reader with DXVA hardware acceleration on a Direct3D 11 device created on the same adapter as the renderer. Media Foundation does not document decoding into Direct3D 12 devices, so the Direct3D 11 device is the decoder's only job.
- Decoded frames go into textures created for sharing between the two APIs. The render thread opens them in Direct3D 12 and draws each as one textured quad. A fence shared between the devices orders decode and draw. There is no copy per frame.
- The Media Foundation Media Engine was rejected: it adds a copy per frame, is unsupported on Windows Server, and owns its own clock. Direct3D 12 video decoding was rejected for now because it needs our own demuxers and bitstream parsers; it remains possible later behind the decoder interface.
- Media Foundation callbacks are implemented as hand-built COM objects with `[UnmanagedCallersOnly]` entry points in the TerraFX style, which works under NativeAOT. Callbacks never let exceptions escape.
- HDR and 10-bit video is tone-mapped to SDR in the shader. HDR output waits for HDR swap chains in the renderer.

### Clocks and the frame loop

- The frame loop stays in On Demand mode. A playing Video schedules a timed wake-up on the Animation Clock when its next frame is due (ADR-0007), as GIFs do; several Videos share wake-ups.
- Muted video runs on the Animation Clock, so pausing, slowing and stepping the clock affects it and tests are deterministic (ADR-0009).
- Video with sound follows the audio clock, which is the master; the Animation Clock only schedules the wake-ups.

### Media Sources and limits

- Apps supply bytes through a public `IMediaByteSource` Strategy with random access. Gooey ships a file source and a plain HTTP source with range requests.
- HLS comes later. DASH and live streams are out.
- Before playback, limits on resolution, duration and bitrate are enforced, and media beyond them is refused with an error. Container and codec parsing is Media Foundation's and is patched by Windows Update; Gooey's own byte sources are fuzzed in CI. Decoding runs in the app's process; moving it out of process is a later option.

### Policies

- **Decoder budget**: the number of concurrent hardware decoders is a Token, default 4. Videos beyond it show their Poster Frame. Playback follows visibility, and the Videos nearest the center of the viewport get decoders first. The policy is a replaceable Strategy, like the GIF playback policy.
- **Shared decoding**: muted looping Videos with the same Media Source share one decode and play in sync, and count once against the budget (Flyweight, as for GIFs). Other Videos decode on their own.
- **Audio focus**: starting audible playback pauses other audible playback in the window; muted clips are not affected. The policy is a replaceable Strategy in the Environment.

### Audio

- The Source Reader supplies decoded audio samples; Gooey writes them to the device through a public `IAudioOutput` Strategy. The Windows implementation uses WASAPI in shared mode. Apps can replace it to route audio elsewhere.
- Volume and mute are per Video or Audio Player, and respect the operating system's mixer.

### Components

- **Video**: plays a Media Source with no controls. Inline clips default to muted, looping and playing while visible. It shows its Poster Frame while not playing; the Poster Frame comes from the app or from the first decoded frame.
- **Audio Player**: play and pause, a waveform with seeking, elapsed and total time, and speed (1×, 1.5×, 2×). The waveform uses peaks from the app when given, otherwise peaks computed off the UI thread and cached per Media Source.
- **Video Player**: a Video with play and pause, a seek bar, volume and mute, speed, captions and fullscreen, built from components Wave 1 to 3 (Button, Slider, Tooltip, Menu). Controls hide during playback and appear on pointer movement or focus.
- **Captions**: WebVTT, styled by Tokens, drawn over the video with a readable background, and exposed to screen readers.
- **Fullscreen**: a public fullscreen API on the platform interface, delivered by Stage 2 of the window-chrome spec (`docs/specs/window-chrome/spec.md`), where Fullscreen is a window state any Chrome Mode can enter. The Video Player's `video.fullscreen` Command makes its window fullscreen and shows the player alone; Esc leaves.
- Every control is a Command: play, pause, seek, volume, mute, speed, captions and fullscreen (ADR-0010). Components meet the components spec's done-checklist.
- Reduced motion keeps clips on their Poster Frame until the user plays them.
- The Automation Tree exposes each Video and player with its role, name, playback state and position (ADR-0008).

### Glossary

- `CONTEXT.md` gains Video, Video Player, Audio Player, Media Source and Poster Frame.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what an app, user or Agent can observe**: which frame is drawn, frames and wake-ups, allocations, the Automation Tree, and errors reported to the app. It never reaches into decoder or pipeline internals.
- **The headless window in `Gooey.Testing` is the main seam**, as in the core and components specs.
- **A synthetic `IVideoDecoder`** produces numbered color frames at a chosen rate. With the recording backend, tests assert exactly which frame is drawn when, that scrolled-out Videos stop decoding, that the budget is respected, and that shared decoding stays in sync.
- **A fake `IAudioOutput`** drives the audio clock, so sync tests run without a sound card and check drift exactly.
- **A fake `IMediaByteSource`** simulates slow, stalled, truncated and hostile input to test buffering, errors and limits.
- **A Media Foundation integration test** decodes a small H.264 file through the real pipeline. It runs in CI if the probe ticket finds an H.264 decoder on the runners, otherwise only on the reference machine. DXVA hardware decoding and the Direct3D 11 to 12 sharing are checked on the reference machine.
- **Scenarios** (ADR-0012): a Chat List with clips every tenth message and the decoder budget full, at 0 bytes allocated per frame and within the Chat List budget; a Video Player playing with captions.
- **Fuzzing**: Gooey's file and HTTP sources and the WebVTT parser are fuzzed in CI.
- **Prior art**: the animated-images spec's playback, visibility and memory rules and its fuzzing ticket; the core spec's headless window and recording backend.

## Out of Scope

- DRM such as PlayReady.
- Camera and screen capture. Microphone capture and recording moved to `docs/specs/media-and-audio/spec.md`.
- Video encoding and transcoding. Audio encoding for voice messages moved to `docs/specs/media-and-audio/spec.md`.
- Playlists.
- Picture-in-picture as a separate operating system window.
- Low-latency UI sound effects for games: a different audio path with its own spec if wanted.
- HDR output.
- DASH and live streams; HLS comes later.
- macOS and Linux media packages.

## Further Notes

- Stage 1 and the probe ticket are ticketed first; later stages are ticketed when they become next.
- The probe ticket checks `Server-Media-Foundation` and the decoders Media Foundation enumerates on a GitHub Windows runner, and records the result in this spec.
- The animated-images spec keeps GIF, APNG, WebP and AVIF; Videos follow the same playback, visibility and memory rules.
- Wide-gamut and HDR colors are defined by the color model (ADR-0027, `docs/specs/color/spec.md`); showing them waits for the same HDR swap chains as HDR video output.
- The Voice Message, Playback Session, Mini Player, Voice Recorder and Audio Level Meter of `docs/specs/media-and-audio/spec.md` build on the Audio Player, the audio clock, audio focus and `IAudioOutput`.
