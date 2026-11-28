# 10: Probe: memory per message at 1,000,000 messages

Status: ready-for-agent
Type: prototype
Blocked by: 01

**Question:** what does each loaded message cost in memory (the prefix sum entry, the ID map, the template key and the app's record reference), and what budget should the 1,000,000-message Scenario hold?

- [ ] Load 1,000,000 synthetic messages and record GC heap, working set and the cost per message, split by structure.
- [ ] Compare with the spike's numbers for 100,000 messages.
- [ ] Record the result and the chosen budget under "Further Notes" in the spec, with the hardware and SDK version.
- [ ] If the cost per message forces a change to the storage layout, write it up for the author before changing anything.
