# 01: Probe the Media Foundation decoders on CI runners

Status: ready-for-agent
Type: research
Blocked by: None (can start immediately)

**What to build:** a one-off workflow job that finds out which Media Foundation decoders the GitHub Windows runners have, so the spec knows where the Media Foundation integration test can run.

- [ ] The job reports whether the `Server-Media-Foundation` feature is installed or can be installed on the runner.
- [ ] The job lists the video decoders Media Foundation enumerates, and says whether H.264, HEVC, VP9 and AV1 are among them, in software and in hardware.
- [ ] The result, with the runner image version, is recorded in the media spec's Testing Decisions.
- [ ] If H.264 is available, the spec states that the integration test of ticket 03 runs in CI; otherwise it runs only on the reference machine.
