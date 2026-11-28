# 08: Image states and box questions

Status: ready-for-agent
Type: task
Blocked by: 03

**What to build:** a developer sends one or more images as part of the state and asks noul, score and box questions about them; box answers locate a region in the image. This is what the Element Reviewer's visual checks need later. It is optional for the first version of the package.

- [ ] Images are sent with multipart upload alongside the text or JSON state.
- [ ] Image requests send the `TypeSafe-Danger-Zone-Images: true` header that the API requires, and only on image requests.
- [ ] Box questions return regions as fractions of the image size, typed.
- [ ] Requests with images to a model that does not support them are rejected before they are sent, with a clear error.
- [ ] Tests cover an image state with each question type against recorded responses.
