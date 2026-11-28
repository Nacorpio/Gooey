# 08: Accessibility and control for Animated Images

Status: ready-for-agent
Type: task
Blocked by: 04, and the automation API (ADR-0008) and Command registry (ADR-0010), which are not yet tracked as issues

**What to build:** users can stop motion, and assistive technology understands animated images. This meets WCAG 2.2.2 (pause, stop, hide) and follows the reduced-motion rules of ADR-0009.

- [ ] With the operating system's reduce-motion setting, an Animated Image shows its first frame and plays on hover or focus.
- [ ] The user can pause and resume every Animated Image.
- [ ] Play and pause are exposed as Commands through Behaviors, so Key Bindings and Agents can control them.
- [ ] The Automation Tree exposes the Animated Image as an image with an animated state and its alternative text.
- [ ] Tests cover reduced motion, pausing by Command, and the Automation Tree node.
