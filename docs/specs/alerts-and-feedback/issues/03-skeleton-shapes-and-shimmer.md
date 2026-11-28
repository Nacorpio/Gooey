# 03: Skeleton shapes and shimmer

Status: ready-for-agent
Type: task
Blocked by: components Wave 1, and core-framework M6 (Animation), not yet ticketed

**What to build:** loading content shows as placeholder shapes with one cheap shared shimmer.

- [ ] Skeleton shapes: text lines, circles and rectangles, sized by Tokens and following Density.
- [ ] One shared shimmer: a single gradient offset animated through the Animation Clock (ADR-0007) drives every Skeleton on screen.
- [ ] With reduced motion, the shimmer is off.
- [ ] A loading region reports itself as busy in the Automation Tree.
- [ ] Tests step the Animation Clock by hand and check one Animation for many Skeletons, reduced motion and the busy state.
