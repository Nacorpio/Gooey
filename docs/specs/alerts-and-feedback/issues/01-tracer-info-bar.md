# 01: Tracer: Info Bar

Status: ready-for-agent
Type: task
Blocked by: components Wave 1

**What to build:** an app shows an important message in a banner that stays until dismissed, with actions that fix the problem.

- [ ] An Info Bar has a severity (info, success, warning, error) with its own icon and color, a title, a message, actions that are Commands, and a close button.
- [ ] It never dismisses itself; closing it runs a Command.
- [ ] Several Info Bars in a region stack, newest on top.
- [ ] It is announced politely, and assertively for errors.
- [ ] Tests show, stack and close Info Bars in a headless window and check the announcements.
