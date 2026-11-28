# 07: Run Timeline density bars and minimap

Status: ready-for-agent
Type: task
Blocked by: 06

**What to build:** the Run Timeline stays fast for any number of Spans and lets the user jump anywhere in a long Run.

- [ ] Spans narrower than one pixel merge into density bars, so draw cost depends on the view's pixel width, not on the Span count.
- [ ] A minimap of the whole Run; dragging in it moves the view.
- [ ] Golden images cover the same Run zoomed in and zoomed out.
