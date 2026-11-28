# 09: Large files

Status: ready-for-agent
Type: task
Blocked by: 03, 06

**What to build:** users open huge files at once.

- [ ] Files up to 1 GB open read-only at once: the buffer loads in chunks and the line index builds in the background with progress.
- [ ] Highlighting turns off above a size Token (50 MB by default).
- [ ] Editing is allowed up to a second Token (200 MB by default); above it the file opens read-only with an Info Bar explaining why.
- [ ] The first screen of a 1 GB file appears in under 300 ms.
