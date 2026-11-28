# 03: Fuzz the GIF decoder in CI

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** a fuzz harness for the GIF decoder that runs on every CI build, so malformed or hostile GIFs from chats and the web cannot crash, hang or exhaust memory in an app.

- [ ] A fuzz target feeds mutated GIF bytes to the decoder, seeded from the golden-test corpus.
- [ ] CI runs the fuzzer for a fixed time on every build and fails on a crash, a hang past the decode-time limit, or memory past the decoded-bytes limit.
- [ ] Every input that once failed is kept in a regression corpus and replayed as a normal test.
- [ ] Multi-frame inputs are covered once ticket 02 lands.
