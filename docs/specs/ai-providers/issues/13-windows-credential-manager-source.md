# 13: Windows Credential Manager credential source

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** a developer tool or a user-configured app stores a provider key in Windows Credential Manager and the provider reads it from there, instead of from an environment variable or a file.

- [ ] A credential source reads, writes and deletes a key in Windows Credential Manager, per provider.
- [ ] Missing keys are reported as an authentication error before any request is sent.
- [ ] Keys are never logged, and are held in memory no longer than a request needs.
- [ ] The source works under NativeAOT.
- [ ] Tests cover read, write, delete and a missing key, running against the real Credential Manager on the Windows CI runner.
