# 03: Choice and score questions, and the model list

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** a developer asks several noul, choice and score questions about one state in a single request and gets each answer back typed, and can list the models System One offers.

- [ ] One request carries many named questions, answered together against the same state.
- [ ] Choice questions take up to 255 named options and return the chosen option, its confidence and the probability of every option.
- [ ] Score questions take an ordered scale of up to 10 levels and return the expected value and the probability of each level.
- [ ] Listing models reads System One's model list into the shared model type, with the decision capability set.
- [ ] Requests that break the documented limits (too many options or levels) are rejected before they are sent, with a clear error.
- [ ] Tests cover every question type against recorded responses.
