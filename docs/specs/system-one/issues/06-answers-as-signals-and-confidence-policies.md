# 06: Answers as Signals, with confidence policies

Status: ready-for-agent
Type: task
Blocked by: 05, and core-framework 02 and 03 (Signals)

**What to build:** a Gooey app asks System One a question without blocking the UI, and the answer reaches the UI as a Signal at the next frame. A reusable confidence policy decides what to do with each answer, so every feature built on System One acts on uncertainty the same way.

- [ ] A decision call runs off the UI thread, and its answer is written to a Signal that updates at the next frame.
- [ ] Applying an answer allocates nothing per frame.
- [ ] A confidence policy is a public, replaceable strategy with three outcomes: act automatically above one threshold, suggest to the user between the thresholds, do nothing below.
- [ ] When there is no network, no key, or an error, the policy reports that no answer is available, so every feature falls back to its manual path.
- [ ] Tests use a fake decision provider and cover each policy outcome and the offline fallback.
