---
status: accepted
---

# Data-oriented Element storage

Element data is stored as structs in contiguous arrays and addressed by integer ID, not as one heap object per Element with a property store (the WPF and Avalonia model). Layout, hit testing and rendering then walk dense arrays, which keeps the CPU cache full and the garbage collector idle, and makes very large trees (for example a chat with 100k messages) cheap. The trade-off is a less familiar programming model for .NET developers: there is no `class Button : Control` to subclass, so the public API must hide the storage behind Components and builders.

## Measurement

Accepted on 2026-11-28 after the Chat List spike (`docs/specs/architecture-spikes/issues/01-chat-list-spike.md`). Scrolling 100,000 messages, struct-of-arrays storage allocated 0 bytes in every frame of every run and caused no garbage collections, while one heap object per Element allocated up to 36 KB in a frame and caused up to 6 gen0 and 2 gen1 collections in 30 seconds. It also used about 30 % less GC heap and 35 % less working set, and started about 200 ms sooner.
