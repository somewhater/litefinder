# Architecture

LiteFinder is intentionally small. The application is a single C# executable that targets .NET Framework 4.8 and paints its own interface with GDI+.

## Layers

```text
Program.cs
  └─ single-instance mutex + message loop
FinderForm (partial)
  ├─ lifecycle, persistence, navigation, tray
  ├─ Layout   — rectangles and DPI-aware sizing
  ├─ Paint    — GDI+ app chrome, file list, dialogs
  ├─ Input    — mouse, keyboard, hit testing, tooltips
  ├─ FileActions / Rename
  └─ Dialogs / L10n / TrayBadge
FileLoader   — directory enumeration, sorting, file-type labels
FileOps      — clipboard, shell copy/move/delete, properties, PowerShell
Native       — Win32 / Shell P/Invoke
Theme        — typography, colors, custom menu renderer
AppState     — hidden config, workspace persistence, autostart
```

## UI and DPI

The window is borderless and custom-painted. Per-monitor DPI awareness is enabled at process start. Layout rectangles are recalculated from the effective DPI scale, and the traffic-light controls live in the top-right corner.

Maximizing is constrained in `WM_GETMINMAXINFO` to the work area of the monitor the window is on. The value Windows expects there is relative to that monitor's origin; absolute coordinates would shift the window by the monitor origin a second time and push it off-screen on every monitor except the primary one. The window position is validated against the current monitors at startup and whenever the display layout changes.

## Responsive UI

Nothing that can block the file system runs on the UI thread:

- `PathProbe` answers "does this folder exist" from a cache and refreshes it on a background thread. An unreachable share can hold `Directory.Exists` for tens of seconds.
- `FileSystemWatcher` starts on a background thread; network locations get no watcher and are re-listed by polling.
- A path typed into the address bar is resolved on a background thread before the app navigates.

## File operations

- Copy/cut use the Windows file clipboard (`CF_HDROP` + `Preferred DropEffect`).
- Paste and move use `SHFileOperation` so Explorer progress/conflicts are preserved.
- Delete uses the Recycle Bin and is confirmed inside the application first.
- The context menu is custom-painted rather than a native shell menu; this avoids crash-prone third-party shell extensions and keeps a consistent style.

## Configuration

```text
%LOCALAPPDATA%\LiteFinder\config.json
```

The app stores workspaces, active path, window geometry, sort order, hidden-file preference, autostart state, and language. The configuration directory and file are marked hidden. `LITEFINDER_DATA_DIR` can override the location for tests.

## Localization

`src/L10n.cs` exposes `L.T(english, chinese)` and `L.F(...)`. English is the default. All UI surfaces call these helpers at paint/build time, so switching language updates the interface immediately; the selection is persisted.

## Tray badge

Closing the main window hides it and shows a small always-visible badge next to the taskbar notification area. The badge is a separate borderless form with `ShowInTaskbar = false`. Left click restores the main window; right click opens a minimal menu whose position is computed in physical pixels from the badge and clamped to the monitor's work area. This avoids relying on the Windows 11 notification-area overflow and on WinForms' DPI-scaled popup placement.

## Single instance

A named mutex prevents duplicate processes. A second launch finds the running window by its stable title and class, posts a registered restore message, and requests foreground activation. The running instance restores its window (moving it back on-screen first if needed), hides the badge, and temporarily raises itself above other windows.

## Build

`build.ps1` compiles all `src/*.cs` with the in-box .NET Framework C# compiler, embeds `assets/app.png`, applies `src/app.manifest`, and produces `LiteFinder.exe`. `package.ps1` creates a portable zip plus SHA-256 checksums for releases.

## Diagnostics

The app writes unhandled UI exceptions to `%TEMP%\litefinder-error.log`. Setting the `LITEFINDER_TRACE` environment variable to a file path also records window, focus and file-system probe events, which helps when reproducing an intermittent problem.