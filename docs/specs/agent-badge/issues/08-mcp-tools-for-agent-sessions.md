# 08: MCP tools for Agent Sessions

Status: ready-for-agent
Type: task
Blocked by: 01, 04

**What to build:** external Agents connected through Gooey's MCP server describe their mission and plan like in-process Agents, and are shown even when they do not.

- [ ] MCP tools begin a session with a mission and plan, update the plan, and mark steps running or done.
- [ ] A tool call made while the session is paused returns a "paused" status after 30 seconds.
- [ ] An external Agent that sends no plan still gets a section named after its MCP client, with each audit trail action as a done step.
- [ ] Tests use a fake MCP client for each case.
