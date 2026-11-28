# 06: Streaming into the Markdown View

Status: ready-for-agent
Type: task
Blocked by: 05, and core-framework 03 (Signal writes from any thread)

**What to build:** an LLM answer streams into a Markdown View token by token, and only the paragraph being written changes on screen; nothing already rendered is laid out again.

- [ ] The Markdown View takes its text from a Signal that a background task appends to.
- [ ] Each update re-parses and re-lays out only the open block; closed blocks are not touched.
- [ ] A Scenario streams a 5,000-word answer with code blocks and a table at 100 tokens per second: p99 frame time within budget, 0 bytes allocated per frame between token arrivals, and no relayout of closed blocks (ADR-0012).
- [ ] Invalidation Causes show that each frame's work came from the open block only.
