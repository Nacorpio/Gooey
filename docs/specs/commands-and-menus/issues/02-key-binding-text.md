# 02: Key Binding text

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** shortcuts are shown with the keys printed on the user's own keyboard.

- [ ] Key Bindings are formatted for the platform: modifier names and order as Windows shows them.
- [ ] A binding stored as a virtual key shows the key of the active keyboard layout, on Windows through `MapVirtualKeyEx`.
- [ ] Chords show as sequences, such as Ctrl+K Ctrl+S.
- [ ] A keyboard layout change updates the text through the platform keyboard-layout service.
- [ ] Tests use a fake keyboard layout for US, German, French and Nordic layouts.
