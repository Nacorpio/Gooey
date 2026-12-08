# 09: Clickable links

Status: ready-for-agent
Type: task
Blocked by: 02, and core-framework 48 (hover and pressed) and 55 (click gestures)

**What to build:** URLs and file paths in the Terminal Surface are underlined on hover and open when clicked, and links sent through escape sequences work too.

- [ ] Link detection is a replaceable strategy; the built-in one finds URLs.
- [ ] Hyperlinks set by the OSC 8 escape sequence are supported through the parser of ticket 04.
- [ ] Hovering a link underlines it and shows the target; clicking opens it through a replaceable handler.
- [ ] Detection runs when rows change, never per frame.
- [ ] Tests cover detected and OSC 8 links, hover and click through the headless window.
