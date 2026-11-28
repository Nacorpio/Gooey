# 14: OAuth PKCE for OpenRouter user-owned keys

Status: ready-for-agent
Type: task
Blocked by: 02, 13

**What to build:** a user of a distributed Gooey app signs in with their own OpenRouter account and the app receives a key that belongs to the user, so the developer never ships a key (`docs/research/openrouter-api.md`).

- [ ] The app opens the OpenRouter authorization page in the user's browser with a PKCE challenge and receives the callback on a local loopback address.
- [ ] The code is exchanged for a key, which is stored through the Credential Manager source of ticket 13.
- [ ] The user can sign out, which deletes the stored key.
- [ ] A cancelled or failed sign-in is reported clearly and leaves no partial state.
- [ ] Tests cover the flow against a fake authorization server; one manual check against OpenRouter is recorded in this file.
