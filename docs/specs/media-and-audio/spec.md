# Media and audio: the Playback Session, Voice Message, Mini Player, Voice Recorder and Audio Level Meter

Status: ready-for-agent

Grilled with the author on 2026-11-28 in two rounds; every recommendation was accepted. This is category 23 of the Component categories in the components spec's Further Notes, and it extends the media spec (`docs/specs/media/spec.md`): it builds on its Audio Player, audio clock, audio focus and `IAudioOutput`, and brings microphone capture and audio encoding, which the media spec left out, into scope. It also builds on the chat-list spec (attachment Slot), the app-shell-and-navigation spec (Slots, Status Bar), the settings-and-preferences spec (`ISettingsStore`) and the text display helpers.

## Problem Statement

Voice messages are a core part of chat. The media spec's Audio Player plays one, but a chat app needs more: a bubble that shows whether a message was heard, playback that keeps going when the bubble scrolls out of view and is recycled, the next unheard message playing on its own, a transcript, and a way to record a message in the first place. Recording brings privacy duties: the user must always know the microphone is on, and an Agent must never start it unseen. Gooey has no capture, no encoding, no playback that outlives an Element, and no level meter.

## Solution

- **Playback Session**: playback owned by the window's Environment and keyed by Media Source, so it outlives the Element that started it, with a public **Playback Queue** Strategy (`IPlaybackQueue`) for auto-play.
- **Voice Message**: a chat-bubble preset over the Audio Player, with played state, waveform, speed and a transcript from the app or a public **Transcriber** Strategy (`ITranscriber`).
- **Mini Player**: controls for the current Playback Session while its bubble is out of view.
- **Voice Recorder** (Stage 2): hold, slide and lock to record, with a live waveform and review before sending, on a public `IAudioInput` Strategy and a public `IAudioEncoder` Strategy.
- **Audio Level Meter** (Stage 2): input or output level with peak hold and a clip indicator.
- **Recording Indicator** (Stage 2): always visible while the microphone is on.
- A bridge package, **`Gooey.Chat.Media`**, connects the Chat List to voice messages, so neither `Gooey.Chat` nor `Gooey.Media` depends on the other.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. Voice Message and Playback Session | media Stage 3a (Audio Player), settings-and-preferences Stage 1, app-shell-and-navigation Stage 1, chat-list Stage 1 | Playback Session, `IPlaybackQueue`, Voice Message, transcripts and `ITranscriber`, Mini Player, `Gooey.Chat.Media` |
| 2. Recording | Stage 1 | `IAudioInput` with WASAPI capture, Audio Level Meter, Voice Recorder, `IAudioEncoder` with AAC-LC in M4A, Recording Indicator |
| 3. Opus | Stage 2 | `Gooey.Media.Opus`, wrapping libopus |

Tickets are written for Stage 1 only.

## User Stories

### Listening

1. As a chat user, I want to see which voice messages I have not heard, so that I never miss one.
2. As a chat user, I want a voice message to keep playing when I scroll away, so that I read while I listen.
3. As a chat user, I want a small player to control what is playing when its message is out of view, and to jump back to it, so that I stay in control.
4. As a chat user, I want the next unheard voice message to play on its own, so that I listen to a conversation in one go.
5. As a chat user, I want my chosen playback speed remembered, so that I set it once.
6. As a chat user, I want a transcript I can read, select and search, so that I read a voice message when I cannot listen.
7. As an app developer, I want to supply transcripts from my service or plug in my own transcriber, so that transcripts come from where I choose.

### Recording (Stage 2)

8. As a chat user, I want to hold to record, slide to cancel and slide up to lock, so that recording feels like other chat apps.
9. As a keyboard user, I want Space or Enter to start and stop recording and Esc to cancel, so that I record without a pointer.
10. As a user, I want a live waveform and the elapsed time while recording, and to review before sending, so that I know what I send.
11. As a user, I want a visible indicator whenever the microphone is on, even when the recorder is scrolled away, so that I am never recorded unknowingly.
12. As a user, I want a clear message and a link to settings when microphone access is denied, so that I can fix it.
13. As an app developer, I want recordings in AAC or Opus, or raw through my own encoder, so that they match my service.
14. As an app developer, I want a level meter for input and output, so that I build recording and call screens.

### Agents, contributors and performance

15. As a user, I want an Agent to need my confirmation before it starts recording, so that no Agent listens behind my back.
16. As an Agent author, I want to play voice messages and read their transcripts, so that my Agent works with voice conversations.
17. As a contributor, I want fake audio input and output, queues and transcribers, so that playback and recording are tested without sound hardware.
18. As a user, I want a chat of 1,000 voice messages to scroll smoothly while one plays, so that voice never slows the chat.

## Implementation Decisions

### Packages

- `Gooey.Media` holds the Playback Session, `IPlaybackQueue`, Voice Message, `ITranscriber`, Mini Player, and from Stage 2 `IAudioInput`, `IAudioEncoder`, the Audio Level Meter, the Voice Recorder and the Recording Indicator.
- `Gooey.Media.Windows` adds WASAPI capture and the Media Foundation AAC encoder in Stage 2.
- `Gooey.Chat.Media` is a bridge that depends on `Gooey.Chat` and `Gooey.Media`: the Chat List voice message template and the next-unplayed-message queue. `Gooey.Chat` still does not depend on `Gooey.Media` (ADR-0021).
- `Gooey.Media.Opus` (Stage 3) wraps libopus through P/Invoke for NativeAOT.

### Playback Session

- A Playback Session is owned by the window's Environment and keyed by Media Source. Voice Messages, the Mini Player and Automation attach to it and detach from it; none of them owns it.
- A virtualized bubble that is recycled while playing detaches; playback continues, and the bubble reattaches when its message scrolls back.
- Sessions follow the media spec's audio focus policy: starting one pauses other audible playback in the window.
- `IPlaybackQueue` is a public Strategy that supplies the next item when a session ends. With none, playback stops.

### Voice Message

- A chat-bubble preset over the Audio Player: play and pause, waveform with seeking, elapsed and total time, speed.
- The played state is a Signal owned by the app, because only the app knows what was heard on other devices; the bubble marks it played when playback starts. Unplayed messages show a dot.
- The waveform uses peaks from the app, or peaks computed off the UI thread, as in the Audio Player.
- The chosen speed is stored per user through `ISettingsStore`.
- A progress ring shows while the Media Source buffers.

### Transcripts

- The transcript is text from the app, or comes from a public `ITranscriber` Strategy with no built-in implementation.
- The bubble shows "Transcribing…" and then the text, which expands, can be selected, and is found by search.

### Mini Player

- Placed in an App Shell Slot by default; apps can place it elsewhere.
- Shows the source label (sender and time), play and pause, speed, progress and close.
- Appears only while a session is playing or paused and its bubble is out of view.
- Activating the label runs a "jump to source" Command that the app or `Gooey.Chat.Media` handles, such as scrolling the Chat List to the message.

### Recording (Stage 2)

- `IAudioInput` is a public Strategy; the Windows implementation uses WASAPI capture on its own audio thread. Live peaks reach the UI through a lock-free ring, without allocations.
- Microphone access follows the operating system's privacy settings; when access is denied, the recorder says so and links to the setting.
- The Voice Recorder: hold to record, slide to cancel, slide up to lock; Space or Enter starts and stops, Esc cancels; a live waveform and elapsed time; a maximum duration Token; review in the Audio Player, then send or discard. Send is a Command, so the app decides what sending means.
- `IAudioEncoder` is a public Strategy; the default writes AAC-LC in M4A through Media Foundation.
- The Recording Indicator is visible whenever capture runs: in the recorder, and in the App Shell's Status Bar when the recorder is out of view.
- Capture stops when the window closes or the app is suspended.

### Audio Level Meter (Stage 2)

- A horizontal or vertical bar on a dBFS scale, with peak hold and a clip indicator.
- It reads an `IAudioInput` or a Playback Session. Peaks are reduced on the audio thread; the UI reads one value per frame.
- It is decoration to Automation unless the app asks for its level, so screen readers are not flooded.

### Commands, Automation and Agents

- Commands: `voice.play`, `voice.pause`, `voice.setSpeed` and `voice.showTranscript`; in Stage 2, `voice.record`, `voice.cancel` and `voice.send`.
- `voice.record` has the Command Risk "needs confirmation" when an Agent starts it; `voice.send` follows the app's own Command Risk.
- Automation exposes the playback state, position, duration, played state and transcript. Audio data never crosses Automation and never enters the Flight Recorder.

### Glossary

- `CONTEXT.md` gains a Voice and audio section with Playback Session, Playback Queue, Voice Message, Mini Player, Transcriber, Voice Recorder, Audio Level Meter and Recording Indicator.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: playback state and position, the played Signal, drawn pixels, Automation values, Commands and allocations.
- **Fakes through public Strategies**: the media spec's fake `IAudioOutput`, which drives the audio clock; a fake Media Source; fake `IPlaybackQueue`, `ITranscriber` and settings store; in Stage 2, a fake `IAudioInput` that generates a sine wave and a fake `IAudioEncoder`.
- **Session tests**: a playing bubble recycles and playback continues; audio focus pauses other sound; the queue plays the next unplayed item.
- **Scripted Input Events and Commands** for play, speed, transcript and jump to source; in Stage 2, for hold, slide, lock and the keyboard.
- **The headless window in `Gooey.Testing`**, with golden images (WARP) of the Voice Message states (unplayed, playing, played, buffering, transcribing, transcript) and the Mini Player at each Density, light, dark, high contrast and right-to-left, and Automation assertions that state, duration and transcript are exposed and audio data is not.
- **Scenarios** (ADR-0012), each at a p99 frame time under 8 ms and 0 bytes allocated per frame after warm-up:
  - Scrolling a Chat List of 1,000 voice messages while one plays and recycles out of view into the Mini Player.
  - Stage 2: recording at 48 kHz with a live waveform and two Audio Level Meters.
  - Stage 2: 32 Audio Level Meters on one screen.
- **No test-only hooks.**

## Out of Scope

- Camera and screen capture.
- Music playlists and music-player UI.
- Voice and video calls.
- A built-in speech-to-text engine.
- Low-latency UI sound effects (the media spec's note stands).

## Further Notes

- Stage 1 is ticketed under `issues/`; Stages 2 and 3 are ticketed when they become next.
- `Gooey.Chat.Media` and, later, `Gooey.Media.Opus` are noted in ADR-0021.
