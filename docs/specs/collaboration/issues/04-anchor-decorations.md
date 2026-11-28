# 04: Anchor decorations

Status: ready-for-agent
Type: task
Blocked by: 01, rich-text-editing 03, code-and-text-views 02, review-and-inspection Stage 2 (Annotation Pin Layer)

**What to build:** commented content is marked without changing the document.

- [ ] A decoration layer outside the document: highlights never sync, enter undo or export.
- [ ] Text Ranges show a Token background in the Rich Text Box and the Code Editor; Elements and canvas points show pins through the Annotation Pin Layer; Image Regions show an outline.
- [ ] The active thread's decoration is stronger; resolved threads show none.
- [ ] Tests check that exporting and undoing ignore decorations, and golden images show each kind.
