# 03: Stream a response

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** a developer streams a reply and receives text as it arrives, then the usage and the finish reason, so a chat app can show a response while the model writes it. The stream event is a `[Union]` struct, as `AGENTS.md` requires for per-frame paths, so streaming does not box.

- [ ] The stream event type has the cases text delta, reasoning delta, tool call delta, usage, completed (with finish reason) and failed (with an error), as a `[Union]` struct.
- [ ] The server-sent-events parser handles comment lines used as keep-alives, the final usage chunk that arrives with non-empty choices, errors sent mid-stream at status 200, and error bodies inside 200 responses.
- [ ] Cancelling the enumeration closes the connection.
- [ ] Parsing allocates 0 bytes per event in steady state, checked by a test.
- [ ] Tests replay recorded streams covering every case above.
