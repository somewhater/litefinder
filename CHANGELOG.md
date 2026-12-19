# Changelog

All notable changes to LiteFinder are documented here.

## [2.1.5] - 2026-12-19

### Fixed

- "Open in Terminal" could open nothing when LiteFinder ran without administrator rights while an elevated Windows Terminal instance was already open: `wt.exe` started and exited without showing a window. LiteFinder now detects that combination and opens PowerShell 7 (or Windows PowerShell) in its own console window instead. Elevated LiteFinder, and normal sessions where the terminal runs at the same level, keep using Windows Terminal as before.

## [2.1.4] - 2026-12-19

### Fixed

- "Properties" in the file context menu opened nothing. The shell only honours the `properties` verb when invoked with `SEE_MASK_INVOKEIDLIST`, which the stock .NET launcher does not pass. The property sheet is now invoked directly and on its own thread, so it opens and the window stays responsive while it is shown.
- Context menu rows: labels sat visibly above the row centre and above the icon because GDI centres the font's line box, not the glyphs. Labels and icons are now nudged onto the row centre.
- In the English menu the "Delete" label no longer looks disabled: the renderer mistook it for its own shortcut hint because both read `Delete`.

## [2.1.3] - 2026-12-19

### Changed

- Context menu icons are centred next to their text and share one visual size; symbol glyphs used to sit a few pixels off, each at its own offset.
- Separator rules start under the text column and end at the same right margin as the shortcut text, at every scale factor.
- Rows are slightly tighter and icons a little darker.

## [2.1.2] - 2026-12-19

### Changed

- The "Date Modified" column always shows the year, including for files of the current year: `2026-12-04 09:21` (English) or `2026/12/4 09:21` (Chinese). The "Today" and "Yesterday" abbreviations are gone.

## [2.1.1] - 2026-12-19

### Added

- An "up" button next to Back and Forward goes to the parent folder. `Alt+Up` does the same from the keyboard.

### Changed

- The Back, Forward and Up buttons use the Windows symbol font: smaller and lighter arrows instead of the large hand-drawn chevrons.
- The folder icon inside the address bar is decorative; going up is done with the new button.
- The address bar starts after the third navigation button.

## [2.1.0] - 2026-12-19

### Added

- The installed version is shown at the bottom-left of the window. Clicking it opens the releases page.

### Changed

- The address bar scales with the window again: it takes a fixed share of the window width instead of a fixed size, while never reaching the window buttons, so a title area for dragging and double-click maximizing remains next to it.
- The "Launch at startup" label at the bottom-left is larger and darker.

## [2.0.4] - 2026-12-19

### Changed

- The window and tab opened by "Open in Terminal" are titled after the shell they run, such as `PowerShell 7` or `Windows PowerShell 5.1`, instead of the executable path.

## [2.0.3] - 2026-12-18

### Added

- "Open in Terminal" in the file, folder, workspace and background context menus: opens Windows Terminal at the current folder, running PowerShell 7 when it is installed and Windows PowerShell otherwise. On a system without Windows Terminal, PowerShell 7 opens in its own window; the item is only offered when either exists. The existing entry is now labelled "Open in Windows PowerShell".

## [2.0.2] - 2026-12-18

### Changed

- The address bar is shorter: it no longer stretches with the window and is capped at a fixed width, leaving a plain title area next to it for dragging and double-click maximizing. Long paths are shortened with an ellipsis.

## [2.0.1] - 2026-12-18

### Fixed

- Maximizing on a monitor other than the primary one placed the window off-screen, where it could only be closed from Task Manager. The maximized position is now computed relative to the work area of the monitor being maximized.
- The saved maximized state is restored on the correct monitor at startup.
- A window that ends up off-screen (disconnected monitor, stale position) is brought back onto a visible monitor when the display layout changes or the app is reactivated.
- Unreachable network locations no longer freeze the window. Directory existence checks, change-notification startup and typed address resolution now run off the UI thread; network folders are refreshed by polling instead of change notifications.
- Clicking the address bar no longer re-enters focus logic: the inline editor ends cleanly, and a slow or unreachable location no longer leaves an empty bar and a frozen window.
- The tray menu opens next to the floating badge and is clamped to the monitor that hosts it, instead of appearing far away on scaled or multi-monitor desktops.
- The floating tray badge is anchored to the taskbar notification area.
- A stale drag state could turn a later click into an unintended window move.
- Context menus release their window after closing.
- English dates no longer follow the OS locale (zh-CN systems showed `12月 4`).
- The Recycle Bin confirmation always shows on top, so it cannot leave the window waiting behind another one.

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