# 08: Run Controls

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** a user pauses, resumes, stops, retries, forks and limits Runs through Commands.

- [ ] Commands `agent.run.pause`, `agent.run.resume`, `agent.run.stop`, `agent.run.retry`, `agent.run.fork` and `agent.run.setConcurrency`.
- [ ] Controls the source does not support, by its capability flags, are hidden.
- [ ] Stopping a Run with descendants, or all Runs, asks for confirmation.
- [ ] An Agent may invoke these only on its own descendant Runs.
