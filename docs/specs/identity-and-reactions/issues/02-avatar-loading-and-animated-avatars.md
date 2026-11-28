# 02: Avatar loading and animated avatars

Status: ready-for-agent
Type: task
Blocked by: 01, and animated-images 04 (one GIF on screen)

**What to build:** an Avatar never shows an empty hole, and animated avatars stay calm in a long chat.

- [ ] Initials show until the image is decoded, then the image replaces them without a layout change.
- [ ] A failed image shows the icon fallback.
- [ ] Animated avatars play through Animated Image on hover only by default, and stay on their first frame with reduced motion.
- [ ] Tests use a fake image source through the public Image Strategy to simulate slow, failed and animated pictures.
