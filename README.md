# LiteFinder

**A lightweight, portable, macOS-inspired file workspace manager for Windows.**

[![Build](https://github.com/somewhater/litefinder/actions/workflows/build.yml/badge.svg)](https://github.com/somewhater/litefinder/actions/workflows/build.yml)
[![Release](https://img.shields.io/github/v/release/somewhater/litefinder?style=flat-square)](https://github.com/somewhater/litefinder/releases)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

**English** · [中文](README.zh-CN.md)

![LiteFinder](screenshots/preview.png)

## Why LiteFinder exists

Windows Explorer is fine for a quick look, but tiring for real work across many folders:

- Too many Explorer windows pile up on the desktop.
- Switching between Explorer tabs at the top is fiddly when you work with several folders.
- Closing an Explorer window loses the current path.
- Reopening a deep folder means clicking through the same long path again.
- Repeating that every day wastes time and attention.

LiteFinder keeps all of that in one place: a persistent workspace sidebar on the left, a file list on the right, and the last folder restored when you come back.

## What it does

- **Workspaces in the sidebar**: keep frequent folders permanently, switch with one click.
- **Remembers where you were**: closing/reopening the app returns to the last path.
- **Address bar**: click to edit, or type a folder path and press Enter; new paths are added to the sidebar automatically.
- **Native Windows operations**: real clipboard, Recycle Bin (with confirmation), rename, properties, open with, show in Explorer, open in Windows PowerShell, open in Terminal (Windows Terminal with PowerShell 7; a PowerShell console when Windows Terminal cannot take a window from this process).
- **One window, no clutter**: no pile of Explorer windows; a single workspace-oriented window.
- **Tray and taskbar**: close to a small tray badge; launching again restores and raises the window.
- **Multi-monitor safe**: maximizes on the monitor it is on, never ends up off-screen, and the tray menu opens next to the badge.
- **No freezing on bad paths**: an offline network share or a disconnected drive never stalls the window.
- **Version label**: the installed version sits at the bottom-left; click it to open the releases page.
- **Portable and bilingual**: one `LiteFinder.exe`, English by default, `中 / EN` toggle in the top-right corner.
- **Lightweight**: custom-painted GDI+ UI, no installer, no Electron/WebView, no third-party runtime.

## Download

Get the portable build from **[GitHub Releases](https://github.com/somewhater/litefinder/releases)**.

```text
LiteFinder-v2.1.5.zip
  LiteFinder.exe
  README.md / README.zh-CN.md
  LICENSE
  SHA256SUMS.txt
```

Configuration lives in `%LOCALAPPDATA%\LiteFinder\config.json`; nothing is written next to the exe.

## Build

```powershell
.\build.ps1
```

Windows + .NET Framework 4.8 + PowerShell; Visual Studio is not required. Create a release package with `.\package.ps1 -Version 2.1.5`.

## More

- [Architecture](docs/ARCHITECTURE.md)
- [Changelog](CHANGELOG.md)
- [Contributing](CONTRIBUTING.md)
- [Security & privacy](SECURITY.md)

All screenshots use a synthetic demo workspace; no personal paths are included.

## License

[MIT](LICENSE)