# 03: The Message Source and history loading

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** the Chat List loads older and newer pages through a Message Source the app controls, and prepending history never moves the view.

- [ ] `IMessageSource` is a public Strategy that loads pages of older and newer messages and a window around a target message ID.
- [ ] Scrolling near an open end loads the next page; `chat.loadOlder` does the same on request.
- [ ] Prepending a page keeps the anchored message at the same pixel.
- [ ] Loading and error rows show at an open end; an error row offers retry.
- [ ] Gaps in history are allowed and shown as open ends.
- [ ] Tests use a fake Message Source that simulates slow pages, gaps and errors.
