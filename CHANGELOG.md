# Changelog

All notable changes to LiteFinder are documented here.

## [2.0.0] - 2026-12-04

### Added

- Bilingual interface: English by default, Chinese available at runtime.
- Top-right `中 / EN` language toggle, persisted in the user configuration.
- Floating tray badge with a minimal right-click menu (`Open LiteFinder` / `Exit LiteFinder`).
- Keyboard shortcuts panel behind the `?` button.
- In-app confirmation before moving items to the Recycle Bin.
- Native "Open in PowerShell" action for files, folders, and workspaces.
- Address-bar path entry now adds new folders to the workspace list automatically.
- Single-instance activation: launching again or clicking a pinned taskbar icon restores and raises the running window.

### Changed

- Open Workspace moved to the top-left beside the application logo.
- Window controls are on the right, with always-visible − / + / × glyphs.
- Larger gap between the address bar and window controls.
- Menu icon/text alignment polished.
- Default window behavior now hides to the tray badge instead of exiting.

### Fixed

- Single-instance restore could show only the tray badge.
- Restored window could appear behind other applications.
- Taskbar icons could become stuck after closing to the tray.

## [1.0.0] - 2026-12-03

- Initial public source release.
- Portable single-exe Windows file workspace manager.
- macOS-inspired custom-painted UI, workspace sidebar, address bar, file list.
- Native file operations, custom context menus, autostart, and persistent configuration.