# 07: Outline on the Element an Agent acts on

Status: ready-for-agent
Type: task
Blocked by: 01, core-framework M8 (Overlays)

**What to build:** while a step runs, an outline marks the Element the Agent is acting on, so the user sees where it acts.

- [ ] The outline is drawn in an Overlay around the target Element for the length of the step, and follows the Element if it moves.
- [ ] Its color is a Token; reduced motion removes its animation but keeps the outline.
- [ ] It does not change the Element's layout or its Automation semantics.
- [ ] Golden images cover the outline on several Components and Theme Variants.
