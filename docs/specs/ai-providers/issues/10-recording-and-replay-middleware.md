# 10: Recording and replay middleware

Status: ready-for-agent
Type: task
Blocked by: 03

**What to build:** a test or tool records real requests and responses to files once, then replays them offline and deterministically, so tests and the Element Reviewer's Agent pre-review run without a network or a key.

- [ ] A recording decorator saves each request with its complete response or its stream of events, including timing, to a file.
- [ ] A replay provider answers matching requests from the files, streams events in the recorded order, and fails clearly on a request it has no recording for.
- [ ] Recordings never contain keys.
- [ ] Recording files are readable text, so changes show up in review.
- [ ] Tests record and replay a complete request, a stream and a failure.
