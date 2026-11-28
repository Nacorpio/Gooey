# 09: Redaction middleware

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** an app configures secrets and kinds of personal data to remove, and they are stripped from every request before it leaves the machine.

- [ ] A Redaction decorator wraps any chat or decision provider and implements the same interface.
- [ ] Redaction rules are replaceable strategies; built-in rules cover configured literal secrets and common patterns such as API keys and email addresses.
- [ ] Redaction runs on message text and tool arguments before sending, and the redacted request is what any later middleware, such as recording or logging, sees.
- [ ] Tests cover each built-in rule and show the original text never reaches the inner provider.
