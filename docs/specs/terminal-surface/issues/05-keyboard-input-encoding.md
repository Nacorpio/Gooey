# 05: Keyboard input encoding

Status: ready-for-agent
Type: task
Blocked by: 01, and core-framework 50 (keyboard events) and 51 (focus navigation)

**What to build:** a focused Terminal Surface turns key presses into the byte sequences a terminal program expects, so the same encoding serves the Console now and a real shell through the Shell Host later.

- [ ] The surface takes keyboard focus and shows a focused cursor.
- [ ] Key presses, including modifiers, function keys and arrows, encode as xterm-style sequences.
- [ ] Application cursor and keypad modes switch the encoding as the parser of ticket 04 requests.
- [ ] Encoded input is delivered to a replaceable consumer, which the Console and the Shell Host each implement.
- [ ] Tests send Input Events through the headless window and check the encoded bytes.
