# 06: Tool calls from Commands

Status: ready-for-agent
Type: task
Blocked by: 03, and core-framework 07 (Command parameter schemas)

**What to build:** a model calls the app's registered Commands as tools: the Command registry supplies the tools with their generated schemas, the model's tool calls arrive assembled from the stream, and their results go back in the next request (ADR-0010). Every tool call passes through Command Risk before it runs.

- [ ] Registered Commands become the request's tools directly, with their names, descriptions and parameter schemas from the registry.
- [ ] Tool call deltas are assembled from the stream into complete calls with parsed arguments.
- [ ] Before a tool call runs, its Command Risk is checked, and calls above safe wait for confirmation through a replaceable confirmation hook that the Agent Badge can later implement.
- [ ] Tool results are sent back as tool messages in the next request.
- [ ] Tests cover one tool call, parallel tool calls, malformed arguments and a destructive Command waiting for confirmation.
