# 49: Hit testing and wheel respect clipping and scrolling

Status: ready-for-agent
Type: task
Blocked by: 47

**What to build:** input lands on what the user sees: clipped-away and scrolled-out content takes no input, and the wheel scrolls the nearest scrollable Element, including the virtualized list.

- [ ] Hit testing ignores the part of an Element outside the clip of an ancestor, and accounts for scroll offsets (ticket 29) and virtualized items (ticket 30), so only realized items can be hit.
- [ ] A wheel or touch pan Input Event scrolls the nearest ancestor with scrolling that can scroll in that direction, and passes to the next one at the end of its range, as in a nested list.
- [ ] Wheel scrolling is a Behavior that a built-in scroller adds, so an app can replace it or intercept the event.
- [ ] Scrolling moves what is hit in the same frame it is drawn: a test scrolls, then hits a point, and gets the Element that is drawn there.
- [ ] Scrolling a virtualized list of 100,000 items by wheel allocates 0 bytes per frame.
- [ ] `docs/humans/04-input.md` explains clipping and scrolling in the route.
