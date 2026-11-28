# 08: The `when` node

Status: ready-for-agent
Type: task
Blocked by: 07

**What to build:** part of a document shows only while a Boolean holds.

- [ ] A `when` node binds to a Boolean from a Data Source or the `state` block, with no operators, and shows its children only while the value is true.
- [ ] A binding to a value that is not a Boolean is an error.
- [ ] Switching the value adds or removes the children without rebuilding their siblings.
- [ ] Tests flip a fake Data Source's Boolean and a state Boolean and assert on what is drawn and on the Automation data.
