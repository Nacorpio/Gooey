# 01: Piece tree Text Buffer

Status: ready-for-agent
Type: task
Blocked by: core Text editing, not yet ticketed

**What to build:** a text buffer that edits large files quickly and gives worker threads consistent copies.

- [ ] The Text Buffer in `Gooey.Components` is a piece tree of UTF-16 text with a line index.
- [ ] Every edit produces an immutable Snapshot without copying the text.
- [ ] Line and offset lookups are logarithmic in the number of pieces.
- [ ] Property tests apply random edit sequences to the buffer and to a reference string and compare them; Snapshots do not change after later edits.
