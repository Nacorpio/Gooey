# 55: Click, double click and drag gestures

Status: ready-for-agent
Type: task
Blocked by: 48

**What to build:** Behaviors can use clicks and drags without each re-implementing thresholds and timing.

- [ ] A click is a press and release on the same Element, with movement under a drag threshold. A double click is two clicks within the system's time and distance.
- [ ] A drag starts when a pressed pointer moves past the threshold, with start, move, end and cancel (Escape, capture lost). Drag does not carry data yet.
- [ ] Thresholds and times come from the platform, and can be set by an app.
- [ ] The cursor shape of an Element can be set (arrow, hand, text, resize), and changes with hover without per-frame code.
- [ ] Touch and pen follow the same gestures; a long press is a secondary click.
- [ ] A headless test with a manual time source covers click, double click, drag, and cancel.
