# LiteFinder

**A lightweight, portable, macOS-inspired file workspace manager for Windows.**

[![Build](https://github.com/somewhater/litefinder/actions/workflows/build.yml/badge.svg)](https://github.com/somewhater/litefinder/actions/workflows/build.yml)
[![Release](https://img.shields.io/github/v/release/somewhater/litefinder?style=flat-square)](https://github.com/somewhater/litefinder/releases)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D4.svg)](#requirements)
[![.NET](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4.svg)](#build-from-source)

**English** · [中文](README.zh-CN.md)

![LiteFinder main window](screenshots/preview.png)

LiteFinder is a single `.exe` (about 250 KB) with no installer, no Electron/WebView, and no third-party runtime dependencies. The interface is custom-painted with GDI+; the app stays lightweight while offering workspaces, native file operations, a bilingual UI, and a reliable tray entry.

## Download

Get the latest portable build from **[GitHub Releases](https://github.com/somewhater/litefinder/releases)**.

```text
LiteFinder-v2.0.0.zip
  LiteFinder.exe
  README.md
  README.zh-CN.md
  LICENSE
  screenshots/
  SHA256SUMS.txt
```

## Highlights

| | |
| --- | --- |
| **Portable** | One executable; no installer, no DLLs, no third-party runtime. |
| **Bilingual** | English by default; toggle `中 / EN` in the top-right corner. |
| **Workspaces** | Keep favorite folders in a sidebar and jump between them. |
| **Native operations** | Real Windows clipboard, Explorer recycle bin, properties, open-with, PowerShell. |
| **Thoughtful UI** | Borderless macOS-inspired chrome, custom menus, keyboard shortcuts panel, high-DPI aware. |
| **Tray behavior** | Close to a floating tray badge above the taskbar; no stuck taskbar icon. |
| **Single instance** | Launching again or clicking a pinned taskbar icon restores the running window. |

## Screenshots

| Main window | Context menu |
| --- | --- |
| ![Main window](screenshots/preview.png) | ![Context menu](screenshots/context-menu.png) |

| Keyboard shortcuts | First run |
| --- | --- |
| ![Keyboard shortcuts](screenshots/shortcuts.png) | ![Welcome](screenshots/welcome.png) |

> All screenshots use a synthetic demo workspace. No personal paths or file names are included.

## Features

- **Workspaces**: native folder picker, multiple selection, sidebar switching, per-workspace context menu.
- **Address bar**: click to edit and navigate; typed folder paths are added to the sidebar automatically; one-click copy.
- **File list**: name / date modified / type / size columns, header sorting, `Ctrl`/`Shift` multi-select, double-click to open.
- **Clipboard**: cut/copy/paste with the real Windows file clipboard, interoperable with Explorer and other apps.
- **Safe delete**: every Recycle Bin deletion asks for confirmation in the app.
- **Context menu**: open, open with, show in Explorer, open in PowerShell, cut, copy, delete, rename, properties, copy path, refresh.
- **Keyboard shortcuts**: `Ctrl+O`, `Ctrl+L`, `Alt+Left/Right`, `Ctrl+C/X/V`, `Delete`, `F2`, `F5`, `Ctrl+A`, `Esc`.
- **Language**: all menus, dialogs, tooltips, toasts, status bar, dates, and file-type labels are localized. The choice is persisted.
- **Autostart**: optional launch at Windows sign-in; starts quietly in the tray.
- **Persistence**: workspaces, last path, window geometry, sorting, hidden-file setting, autostart, and language.

## Requirements

- Windows 10 or Windows 11
- .NET Framework 4.8 (included with current Windows releases)
- No administrator rights required

## Install

1. Download the latest `LiteFinder-v*.zip` from [Releases](https://github.com/somewhater/litefinder/releases).
2. Extract it anywhere.
3. Run `LiteFinder.exe`.

Configuration is written to:

```text
%LOCALAPPDATA%\LiteFinder\config.json
```

The folder and file are marked hidden. No configuration is written next to the executable.

## Build from source

Requirements: Windows, PowerShell 5+, .NET Framework 4.8. Visual Studio is not required.

```powershell
git clone https://github.com/somewhater/litefinder.git
cd litefinder
.\build.ps1
```

The build uses the in-box .NET Framework C# compiler and produces `LiteFinder.exe`.

Create a release package locally:

```powershell
.\package.ps1 -Version 2.0.0
```

This produces `dist/LiteFinder-v2.0.0.zip` and SHA-256 checksums.

## Project layout

```text
src/                  C# source (WinForms + GDI+)
assets/               embedded icon and PNG
screenshots/          documentation screenshots (demo data)
docs/ARCHITECTURE.md  design and internals
build.ps1             single-file build
package.ps1           portable release package
.github/workflows/    CI and tag-driven release workflows
CHANGELOG.md          release history
CONTRIBUTING.md       development guide
SECURITY.md           security and privacy notes
```

## Architecture

LiteFinder targets .NET Framework 4.8 and uses only the in-box Windows stack:

- custom borderless WinForms window with GDI+ painting
- per-monitor DPI awareness and DPI-scaled layout
- `SHFileOperation` for copy/move/recycle-bin operations
- raw `CF_HDROP` clipboard integration
- Win32 P/Invoke for single-instance activation and foreground behavior
- a `L10n` helper for English/Chinese strings
- atomic hidden JSON configuration

See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) for details.

## Versioning

- `main` — active development
- `release/2.0` — stable 2.0 line
- `v2.0.0` — tagged release

Releases are built by `.github/workflows/release.yml` when a `v*` tag is pushed.

## Contributing

Issues and pull requests are welcome. Please read [CONTRIBUTING.md](CONTRIBUTING.md) before opening a PR.

## Security and privacy

LiteFinder has no telemetry, analytics, or network calls. All file operations are local. Please do not include personal paths or screenshots in issues. See [SECURITY.md](SECURITY.md) for reporting.

## License

[MIT](LICENSE) © LiteFinder contributors.

---

If LiteFinder is useful to you, a star helps others find it.