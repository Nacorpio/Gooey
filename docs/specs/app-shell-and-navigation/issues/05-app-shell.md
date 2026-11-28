# 05: App Shell

Status: ready-for-agent
Type: task
Blocked by: 02, 04, components Wave 2 (Splitter), and window-chrome 06 (Title Bar)

**What to build:** an app starts with a standard frame of Title Bar, Navigation, Content, Inspector and Status Bar, which the user arranges and the app remembers.

- [ ] Title Bar, Navigation, Content, Inspector and Status Bar regions; the Inspector and Status Bar are optional.
- [ ] Navigation and Inspector panes resize with the Splitter and collapse.
- [ ] Pane sizes and collapsed states are stored per user through the settings store and restored.
- [ ] The App Shell uses Extended Chrome Mode by default.
- [ ] Apps can arrange the parts without the App Shell.
- [ ] Tests resize and collapse panes and restore them through a fake settings store.
