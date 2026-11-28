# 01: Tracer: Image Diff View

Status: ready-for-agent
Type: task
Blocked by: components Waves 1 to 3, not yet ticketed

**What to build:** a reviewer sees a golden image, a new render and a heatmap of the pixels that changed, end to end through a public comparer.

- [ ] `IImageComparer` is a public Strategy in `Gooey.Components`.
- [ ] The default compares pixels perceptually: a YIQ color delta against a threshold Token, with anti-aliasing detection.
- [ ] Anti-aliased pixels get their own heatmap color and do not count as changes.
- [ ] The Image Diff View shows the golden image, the new render and the heatmap side by side, with the count of changed pixels.
- [ ] Tests use fixture pairs: identical, anti-aliasing noise only, a one-pixel shift and a color change.
