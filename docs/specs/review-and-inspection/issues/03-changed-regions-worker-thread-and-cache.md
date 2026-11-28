# 03: Changed regions, worker thread and cache

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** reviewers find small changes in large images quickly, and CI compares images the same way the reviewer does.

- [ ] Changed pixels are grouped into regions by connected components and boxed in the Image Diff View.
- [ ] The comparison runs SIMD on a worker thread and never blocks the UI thread.
- [ ] Results are cached by the hashes of the two images.
- [ ] The golden-image test runner in `Gooey.Testing` compares through `IImageComparer`.
- [ ] Tests cover a fixture pair with several changed regions.
