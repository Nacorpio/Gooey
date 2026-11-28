# 12: Images through the Animated Image Component

Status: ready-for-agent
Type: task
Blocked by: 05, and animated-images 04 (play one GIF on screen)

**What to build:** images in Markdown, including GIFs, show through the Animated Image Component, so they follow the same playback, sharing, memory and accessibility rules as everywhere else.

- [ ] Markdown images render as Animated Images, with the image's alternative text from the Markdown.
- [ ] Image loading goes through a replaceable resolver, so the app decides how URLs are fetched and which are allowed.
- [ ] While an image loads, a placeholder keeps the layout stable; a failed image shows its alternative text.
- [ ] Golden images cover a loaded image, a placeholder and a failed image.
