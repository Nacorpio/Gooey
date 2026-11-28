# 08: Video Commands, reduced motion and Automation semantics

Status: ready-for-agent
Type: task
Blocked by: 02, core-framework track B (Command registry, tickets 06 and 07)

**What to build:** a Video that users, Key Bindings and Agents control through Commands, that respects reduced motion, and that declares its Automation semantics.

- [ ] Play, pause and mute are Commands with Command Risk, and give the same result as the user's input.
- [ ] With the operating system's reduce-motion setting, clips stay on their Poster Frame until the user plays them.
- [ ] Each Video declares its role, name, playback state and position as data; tests against the Automation Tree are added when core M7 lands.
