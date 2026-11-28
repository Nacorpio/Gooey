# 09: Scroll View

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** a Scroll View with themed scroll bars over the core scrolling primitive, and the public Draggable Behavior.

- [ ] Draggable is a public Behavior, tested on a bare Box; the scroll bar thumb uses it.
- [ ] Scrolling works by wheel, scroll bar, keyboard (arrows, Page Up and Page Down, Home, End), and pen and touch panning.
- [ ] Scroll bars are styled per Part and state from Tokens, and sit on the start side in right-to-left layout where the platform does so.
- [ ] A Scenario scrolling a dense Scroll View stays within budget at 0 bytes per frame.
- [ ] The done-checklist is met: states, golden-image grid, docs.
