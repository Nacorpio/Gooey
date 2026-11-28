# 07: Command parameter schemas for Agents

Status: ready-for-agent
Type: task
Blocked by: 06

**What to build:** every Command carries what an LLM needs to call it as a tool: a JSON schema for its parameters and a description taken from its XML documentation (ADR-0010). The AI provider layer and the System One routing both read this.

- [ ] The source generator emits a JSON schema for each Command's parameters, covering their types, optional parameters and defaults.
- [ ] The record's XML summary becomes the Command's description, and each parameter's documentation becomes its description in the schema.
- [ ] A Command without XML documentation produces a diagnostic, since the summary is the tool description an Agent reads.
- [ ] The registry exposes name, description, schema and Command Risk for every Command.
- [ ] Generator tests check the schema for a sample Command with several parameter types.
