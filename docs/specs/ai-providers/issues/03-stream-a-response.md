# 03: Stream a response

Status: resolved
Type: task
Blocked by: 02

**What to build:** a developer streams a reply and receives text as it arrives, then the usage and the finish reason, so a chat app can show a response while the model writes it. The stream event is a `[Union]` struct, as `AGENTS.md` requires for per-frame paths, so streaming does not box.

- [x] The stream event type has the cases text delta, reasoning delta, tool call delta, usage, completed (with finish reason) and failed (with an error), as a `[Union]` struct.
- [x] The server-sent-events parser handles comment lines used as keep-alives, the final usage chunk that arrives with non-empty choices, errors sent mid-stream at status 200, and error bodies inside 200 responses.
- [x] Cancelling the enumeration closes the connection.
- [x] Parsing allocates 0 bytes per event in steady state, checked by a test.
- [x] Tests replay recorded streams covering every case above.

## Progress

Done. `IAiStreamingProvider` and `AiStreamEvent` are in `Gooey.Ai`; the reader is `ChatStreamParser` in `Gooey.Ai.OpenRouter`, which parses with `Utf8JsonReader` into a reused character buffer. Text deltas therefore point into that buffer until the next event. The allocation test reads 5,000 events and takes the minimum over 5 rounds; it skips in a Debug build, where async methods are classes, and CI runs it in Release. A request refused before the reply starts throws `AiException`; a failure after it starts is an `AiFailed` event.
