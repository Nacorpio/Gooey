# 09: Redaction middleware

Status: in-progress
Type: task
Blocked by: 02

**What to build:** an app configures secrets and kinds of personal data to remove, and they are stripped from every request before it leaves the machine.

- [x] A Redaction decorator wraps any chat or decision provider and implements the same interface.
- [x] Redaction rules are replaceable strategies; built-in rules cover configured literal secrets and common patterns such as API keys and email addresses.
- [ ] Redaction runs on message text and tool arguments before sending (message text is done; tool arguments wait for ticket 06, because chat messages have no tool calls yet), and the redacted request is what any later middleware, such as recording or logging, sees.
- [x] Tests cover each built-in rule and show the original text never reaches the inner provider.
