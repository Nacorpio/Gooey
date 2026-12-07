# 05: Review store and folder layout

Status: ready-for-agent
Type: task
Blocked by: 04

**What to build:** reviews stored next to each Component, through a replaceable store.

- [ ] A public `IReviewStore` Strategy reads and writes records, summaries and images; the file store is the default.
- [ ] The file store writes to `Reviews/<Component>/<version-hash>/` next to the Component's source.
- [ ] `.gitattributes` stores `Reviews/**/*.png` through Git LFS, except `pull-request.png`, which stays a regular file so pull request pages show it.
- [ ] The store finds the latest approved record for a Component and the record a new review follows.
- [ ] Tests use an in-memory store, plus one test of the file store against a temporary folder.
