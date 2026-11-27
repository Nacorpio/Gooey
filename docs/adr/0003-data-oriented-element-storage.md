---
status: proposed
---

# Data-oriented Element storage

Element data is stored as structs in contiguous arrays and addressed by integer ID, not as one heap object per Element with a property store (the WPF and Avalonia model). Layout, hit testing and rendering then walk dense arrays, which keeps the CPU cache full and the garbage collector idle, and makes very large trees (for example a chat with 100k messages) cheap. The trade-off is a less familiar programming model for .NET developers: there is no `class Button : Control` to subclass, so the public API must hide the storage behind Components and builders.
