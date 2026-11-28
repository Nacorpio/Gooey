# Animated images: GIF playback, and the formats after it

Requested by the author on 2026-11-28: "I would also like to support playback of GIF animations within the framework."

## What

An **Animated Image** Component that plays GIF files, designed so the same Component later plays animated PNG (APNG) and animated WebP. Chat apps are the main use: reactions, stickers and inline GIFs, often many on screen at once in a long Chat List, which makes performance and memory the hard part, not decoding.

## Design

### Decoding

- **A managed GIF decoder of our own**, written for NativeAOT and zero allocations after setup: LZW decoding into pooled buffers, with frame disposal methods (none, background, previous), transparency, interlacing, local and global color tables, and the loop count from the NETSCAPE extension. GIF is a small, stable format, so owning the decoder costs little and keeps it cross-platform and free of extra native dependencies.
- APNG and animated WebP come later behind the same decoder interface; Windows Imaging Component (WIC) is a fallback for formats we do not decode ourselves.
- Third-party image libraries are avoided: ImageSharp's license is not free for all commercial use, and SkiaSharp would bring back the dependency that ADR-0002 avoids.
- **Untrusted input.** GIFs arrive from chats and the web, so the decoder enforces limits (dimensions, frame count, total decoded bytes, decode time), never trusts header values, and is fuzzed in CI.

### Playback

- **Frame advance is an Animation (ADR-0009)** on the window's Animation Clock, so pausing, slowing and stepping the clock affects GIFs too, and tests can step them frame by frame.
- **No Continuous mode for GIFs.** A GIF's frames change every 20 to 100 ms or slower, so the frame loop does not switch to Continuous; it wakes in On Demand mode exactly when the next GIF frame is due (ADR-0007). Several GIFs share one wake-up.
- **Delay rules like browsers**: delays below 20 ms are treated as 100 ms, as Chromium and Firefox do, so old GIFs play at the speed people expect.
- **Only visible GIFs play.** A virtualized or scrolled-out GIF pauses and uses no decode time.

### Memory

- **Decoded frames live on the GPU**, in a texture array or atlas pages, and draw as one textured quad (ADR-0002), so a playing GIF costs one quad per frame and no CPU copying.
- **Shared decoding (Flyweight).** Every Element showing the same GIF shares one decoded copy; a reaction GIF repeated 50 times in a chat is decoded once.
- **A memory budget per window.** Small GIFs keep all frames decoded; large ones keep a ring of a few frames decoded ahead on a background thread. The budget is a Token, so apps can tune it.

### Accessibility and control

- **Reduced motion** (ADR-0009): with the operating system's reduce-motion setting, GIFs show their first frame and play on hover or focus.
- **Pause, stop and hide** (WCAG 2.2.2): every Animated Image can be paused by the user, and its Behaviors expose play and pause as Commands, so Key Bindings and Agents can control it (ADR-0010).
- The Automation Tree exposes it as an image with an animated state and its alternative text (ADR-0008).

### Extensibility

- The decoder, the frame cache policy and the playback policy (when to play, loop and pause) are replaceable strategies, so an app can, for example, play GIFs only on hover.

## Planned API sketch

```csharp
// Planned API.
AnimatedImage.Create(new()
{
    Source = ImageSource.FromFile("party.gif"),
    AlternativeText = "Party parrot",
    Playback = Playback.WhenVisible,
    Loop = Loop.AsEncoded,
});
```

## Scenario budget (ADR-0012)

Scroll a Chat List of 100,000 messages in which every tenth message contains a GIF, with 30 GIFs visible and playing: p99 frame time within the Chat List budget, 0 bytes allocated per frame, and decoded-frame memory under the window's budget.

## Decisions (2026-11-28)

1. **All image formats**: GIF first, then APNG, animated WebP and animated AVIF, all behind the same decoder interface and the same Animated Image Component.
2. **Video too**: MP4 (H.264, and HEVC where the system has the codec) and WebM (VP9, AV1) are in scope, mainly for the short looping clips chat services send in place of GIFs. Decoding uses the platform's hardware decoders (Media Foundation with DXVA on Windows), which output frames as GPU textures, so a playing video costs one textured quad per frame and no CPU copy, the same as a GIF. Video likely becomes its own package (working name `Gooey.Media`) because it brings platform codec code; it shares the playback, visibility and memory rules above. Whether audio is in scope is open.
3. **Lottie and SVG**: both wanted. SVG covers static vector images and icons (and SVG's own animations later); Lottie covers vector animations. Both render through Gooey's vector path (ADR-0019's shapes, gradients and clip paths) rather than by rasterizing to bitmaps, so they stay sharp at any DPI. They need the path renderer that ADR-0002 deferred ("paths ... added back only when needed"), which they now justify.

## Open questions

- Video: is audio playback in scope, or only muted looping clips at first?
- Which subset of SVG first: static SVG 1.1 and SVG Tiny, then SMIL and CSS animation inside SVG?
- One package for vector formats (`Gooey.Vector` with SVG and Lottie) or one per format?
