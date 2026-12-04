# LiteFinder

A lightweight, portable, macOS-inspired file workspace manager for Windows.

**English** | [中文](README.zh-CN.md)

![LiteFinder preview](screenshots/preview.png)

LiteFinder is a single `.exe` (about 250 KB) with no installer, no Electron/WebView, and no third-party runtime dependencies. The entire UI is custom-painted with GDI+. It keeps your frequently used folders in a sidebar, gives you a clean file list with native file operations, and can live quietly in the tray.

## Features

- **Portable**: one `LiteFinder.exe`; double-click to run. Settings are stored in a hidden per-user folder, not next to the exe.
- **Bilingual UI**: English by default; switch between English and Chinese with the `中 / EN` control in the top-right corner. The choice is remembered.
- **Workspaces**: add folders with the native folder picker, switch from the sidebar, and remove them from the workspace context menu.
- **Address bar**: click to edit and jump to a path; typed folder paths are added to the sidebar automatically. The copy button copies the current path.
- **File list**: name, date modified, type, size columns; click headers to sort; `Ctrl/Shift` multi-select; double-click to open.
- **Native file operations**: cut/copy/paste with the real Windows file clipboard, delete to the Recycle Bin (with an in-app confirmation), rename, properties, open with, show in Explorer, open in PowerShell.
- **Custom context menu**: macOS/Windows hybrid styling with icons and shortcut hints, while keeping Windows Explorer semantics.
- **Keyboard shortcuts panel**: click the `?` button between the address bar and the window controls.
- **Tray behavior**: close the window to hide it to a small floating tray badge above the taskbar. Click the badge to restore; right-click for **Open LiteFinder** / **Exit LiteFinder**. The taskbar button disappears when hidden, so no stuck taskbar icon.
- **Pinned taskbar**: launching again (or clicking a pinned taskbar icon) restores the existing window and brings it to the front instead of starting a second process.
- **Autostart**: optional launch-at-sign-in; starts hidden to the tray badge.
- **Remembers everything**: workspaces, last folder, window position/size, sort, hidden-file setting, autostart state, and language.

## Screenshots

| | |
| --- | --- |
| ![Main window](screenshots/preview.png) | ![Context menu](screenshots/context-menu.png) |
| ![Keyboard shortcuts](screenshots/shortcuts.png) | ![Welcome](screenshots/welcome.png) |

All screenshots use a synthetic demo folder; no personal paths or file names are shown.

## Run

Download a release, or build from source and run `LiteFinder.exe`:

```powershell
cd litefinder
.\build.ps1
.\LiteFinder.exe
```

Requirements: Windows 10/11 with .NET Framework 4.8 (included in current Windows). The build script uses the .NET Framework C# compiler that ships with Windows; Visual Studio is not required.

Configuration is stored at:

```text
%LOCALAPPDATA%\LiteFinder\config.json
```

The folder and file are marked hidden. Set `LITEFINDER_DATA_DIR` to use a custom data directory (useful for testing).

## Keyboard shortcuts

| Shortcut | Action |
| --- | --- |
| `Ctrl+O` | Open a workspace |
| `Ctrl+L` | Edit the address bar |
| `Alt+Left` | Back |
| `Alt+Right` | Forward |
| `Enter` / double-click | Open a file or folder |
| `Ctrl+C` | Copy selection, or the current path when nothing is selected |
| `Ctrl+X` | Cut selection |
| `Ctrl+V` | Paste |
| `Delete` | Move to the Recycle Bin (asks for confirmation) |
| `F2` | Rename |
| `F5` | Refresh |
| `Ctrl+A` | Select all |
| `Esc` | Cancel editing / close the shortcuts panel |

## Build

- Source: `src/*.cs` (C# 5, .NET Framework 4.8)
- Resources: `assets/app.ico`, `assets/app.png`
- Build: `build.ps1`
- The resulting binary is `LiteFinder.exe`.

```powershell
.\build.ps1
```

The project intentionally avoids third-party libraries. Icons are embedded in the exe; screenshots are not needed at runtime.

## Project layout

```text
src/        C# source
assets/     app icon and embedded PNG
screenshots/ documentation screenshots (demo data)
build.ps1   single-file build script
LICENSE     MIT
```

## Notes

- LiteFinder is a Windows application. It uses Windows Shell APIs for copy/move/delete, properties, open-with, and Explorer integration.
- The tray entry is an always-visible floating badge above the taskbar instead of relying on the Windows 11 notification-area overflow, so it is reachable even when notification icons are hidden.
- The app does not load third-party shell extensions in its context menu by design (stability and portability).
- Screenshots were produced with a synthetic demo workspace.

## License

MIT. See [LICENSE](LICENSE).